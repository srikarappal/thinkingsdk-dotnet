using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
using System.Runtime.InteropServices;

namespace ThinkingSDK
{
    /// <summary>
    /// ThinkingSDK .NET Client
    /// 
    /// AI-powered runtime debugging and insights for .NET applications.
    /// 
    /// Usage:
    ///   ThinkingSDK.Start("user-service", "sk_live_XXXX", "http://localhost:8000");
    ///   
    /// With custom trace ID:
    ///   ThinkingSDK.Start("user-service", "sk_live_XXXX", "http://localhost:8000", "req_abc123");
    /// </summary>
    public static class ThinkingSDK
    {
        private static readonly object _lock = new object();
        private static bool _initialized = false;
        private static bool _active = false;
        
        // Configuration
        private static string _serviceName;
        private static string _apiKey;
        private static string _serverUrl;
        private static string _traceId;
        private static ThinkingSDKConfig _config;
        
        // Runtime components
        private static HttpClient _httpClient;
        private static ConcurrentQueue<object> _eventQueue;
        private static Timer _eventSenderTimer;
        private static Timer _healthCheckTimer;
        private static CancellationTokenSource _cancellationTokenSource;
        
        // Statistics
        private static long _totalEvents = 0;
        private static long _sentEvents = 0;
        private static long _failedEvents = 0;
        
        // Performance monitoring
        private static readonly PerformanceCounter _cpuCounter = 
            new PerformanceCounter("Processor", "% Processor Time", "_Total");
        
        /// <summary>
        /// Start ThinkingSDK with automatic trace ID generation
        /// </summary>
        public static void Start(string serviceName, string apiKey, string serverUrl)
        {
            Start(serviceName, apiKey, serverUrl, GenerateTraceId(), new ThinkingSDKConfig());
        }
        
        /// <summary>
        /// Start ThinkingSDK with custom trace ID
        /// </summary>
        public static void Start(string serviceName, string apiKey, string serverUrl, string traceId)
        {
            Start(serviceName, apiKey, serverUrl, traceId, new ThinkingSDKConfig());
        }
        
        /// <summary>
        /// Start ThinkingSDK with full configuration
        /// </summary>
        public static void Start(string serviceName, string apiKey, string serverUrl, string traceId, ThinkingSDKConfig config)
        {
            lock (_lock)
            {
                if (_initialized)
                {
                    Console.WriteLine("ThinkingSDK already initialized");
                    return;
                }
                
                try
                {
                    // Store configuration
                    _serviceName = serviceName;
                    _apiKey = apiKey;
                    _serverUrl = serverUrl.EndsWith("/") ? serverUrl : serverUrl + "/";
                    _traceId = traceId;
                    _config = config;
                    
                    // Initialize components
                    InitializeComponents();
                    
                    // Set up runtime hooks
                    SetupRuntimeHooks();
                    
                    _initialized = true;
                    _active = true;
                    
                    Console.WriteLine($"ThinkingSDK started for service: {serviceName}, trace: {traceId}");
                    
                    // Send initialization event
                    CaptureEvent("sdk_initialized", new Dictionary<string, object>
                    {
                        ["service_name"] = serviceName,
                        ["trace_id"] = traceId,
                        ["dotnet_version"] = RuntimeInformation.FrameworkDescription,
                        ["os"] = RuntimeInformation.OSDescription,
                        ["config"] = _config.ToDictionary()
                    });
                    
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to start ThinkingSDK: {ex.Message}");
                    Stop();
                }
            }
        }
        
        /// <summary>
        /// Stop ThinkingSDK and cleanup resources
        /// </summary>
        public static void Stop()
        {
            lock (_lock)
            {
                if (!_active)
                {
                    return;
                }
                
                try
                {
                    // Send final statistics
                    CaptureEvent("sdk_stopping", new Dictionary<string, object>
                    {
                        ["total_events"] = _totalEvents,
                        ["sent_events"] = _sentEvents,
                        ["failed_events"] = _failedEvents
                    });
                    
                    // Flush remaining events
                    FlushEvents();
                    
                    // Cleanup timers
                    _eventSenderTimer?.Dispose();
                    _healthCheckTimer?.Dispose();
                    _cancellationTokenSource?.Cancel();
                    _httpClient?.Dispose();
                    
                    _active = false;
                    _initialized = false;
                    
                    Console.WriteLine("ThinkingSDK stopped");
                    
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error during ThinkingSDK shutdown: {ex.Message}");
                }
            }
        }
        
        /// <summary>
        /// Capture a custom event with context
        /// </summary>
        public static void CaptureEvent(string eventType, Dictionary<string, object> data = null, Exception exception = null)
        {
            if (!_active)
            {
                return;
            }
            
            try
            {
                var eventData = new Dictionary<string, object>
                {
                    ["ts"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0,
                    ["pid"] = Process.GetCurrentProcess().Id,
                    ["thread"] = Thread.CurrentThread.ManagedThreadId,
                    ["service"] = _serviceName,
                    ["trace_id"] = _traceId,
                    ["event"] = eventType,
                    ["runtime"] = GetRuntimeInfo()
                };
                
                // Add custom data
                if (data != null)
                {
                    eventData["data"] = data;
                }
                
                // Add exception information
                if (exception != null)
                {
                    eventData["exception"] = new Dictionary<string, object>
                    {
                        ["type"] = exception.GetType().Name,
                        ["message"] = exception.Message,
                        ["stack_trace"] = GetStackTrace(exception)
                    };
                }
                
                // Queue event for sending
                if (_eventQueue.Count >= _config.QueueSize)
                {
                    Interlocked.Increment(ref _failedEvents);
                    Console.WriteLine("ThinkingSDK: Event queue full, dropping event");
                }
                else
                {
                    _eventQueue.Enqueue(eventData);
                    Interlocked.Increment(ref _totalEvents);
                }
                
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to capture event: {ex.Message}");
                Interlocked.Increment(ref _failedEvents);
            }
        }
        
        /// <summary>
        /// Instrument a method with automatic error capture
        /// </summary>
        public static T InstrumentMethod<T>(string methodName, Func<T> method)
        {
            var stopwatch = Stopwatch.StartNew();
            var context = new Dictionary<string, object>
            {
                ["method_name"] = methodName,
                ["start_time"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
            
            try
            {
                var result = method();
                
                stopwatch.Stop();
                context["duration_ms"] = stopwatch.ElapsedMilliseconds;
                context["success"] = true;
                
                CaptureEvent("method_call", context);
                
                return result;
                
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                context["duration_ms"] = stopwatch.ElapsedMilliseconds;
                context["success"] = false;
                
                CaptureEvent("method_exception", context, ex);
                throw;
            }
        }
        
        /// <summary>
        /// Instrument an async method with automatic error capture
        /// </summary>
        public static async Task<T> InstrumentMethodAsync<T>(string methodName, Func<Task<T>> method)
        {
            var stopwatch = Stopwatch.StartNew();
            var context = new Dictionary<string, object>
            {
                ["method_name"] = methodName,
                ["start_time"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
            
            try
            {
                var result = await method();
                
                stopwatch.Stop();
                context["duration_ms"] = stopwatch.ElapsedMilliseconds;
                context["success"] = true;
                
                CaptureEvent("async_method_call", context);
                
                return result;
                
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                context["duration_ms"] = stopwatch.ElapsedMilliseconds;
                context["success"] = false;
                
                CaptureEvent("async_method_exception", context, ex);
                throw;
            }
        }
        
        /// <summary>
        /// Get current SDK statistics
        /// </summary>
        public static Dictionary<string, object> GetStats()
        {
            return new Dictionary<string, object>
            {
                ["active"] = _active,
                ["service_name"] = _serviceName,
                ["trace_id"] = _traceId,
                ["total_events"] = _totalEvents,
                ["sent_events"] = _sentEvents,
                ["failed_events"] = _failedEvents,
                ["queue_size"] = _eventQueue?.Count ?? 0
            };
        }
        
        /// <summary>
        /// Set a new trace ID (useful for new request contexts)
        /// </summary>
        public static void SetTraceId(string traceId)
        {
            _traceId = traceId;
            CaptureEvent("trace_id_changed", new Dictionary<string, object>
            {
                ["new_trace_id"] = traceId
            });
        }
        
        // Private methods
        
        private static void InitializeComponents()
        {
            // HTTP client for sending events
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(_config.HttpTimeoutSeconds);
            _httpClient.DefaultRequestHeaders.Add("X-THINKINGSDK-KEY", _apiKey);
            
            // Event queue
            _eventQueue = new ConcurrentQueue<object>();
            
            // Cancellation token
            _cancellationTokenSource = new CancellationTokenSource();
            
            // Start event sender timer
            _eventSenderTimer = new Timer(SendEventBatch, null, 
                TimeSpan.FromMilliseconds(_config.SendIntervalMs), 
                TimeSpan.FromMilliseconds(_config.SendIntervalMs));
            
            // Start health check timer
            if (_config.EnableHealthChecks)
            {
                _healthCheckTimer = new Timer(PerformHealthCheck, null,
                    TimeSpan.FromMilliseconds(_config.HealthCheckIntervalMs),
                    TimeSpan.FromMilliseconds(_config.HealthCheckIntervalMs));
            }
        }
        
        private static void SetupRuntimeHooks()
        {
            // Set up unhandled exception handler
            AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
            {
                var exception = e.ExceptionObject as Exception;
                CaptureEvent("unhandled_exception", new Dictionary<string, object>
                {
                    ["is_terminating"] = e.IsTerminating
                }, exception);
            };
            
            // Set up unobserved task exception handler
            TaskScheduler.UnobservedTaskException += (sender, e) =>
            {
                CaptureEvent("unobserved_task_exception", new Dictionary<string, object>
                {
                    ["observed"] = e.Observed
                }, e.Exception);
            };
            
            // Set up process exit handler
            AppDomain.CurrentDomain.ProcessExit += (sender, e) =>
            {
                Stop();
            };
        }
        
        private static void SendEventBatch(object state)
        {
            try
            {
                var events = new List<object>();
                var batchSize = Math.Min(_config.BatchSize, _eventQueue.Count);
                
                for (int i = 0; i < batchSize; i++)
                {
                    if (_eventQueue.TryDequeue(out var eventData))
                    {
                        events.Add(eventData);
                    }
                }
                
                foreach (var eventData in events)
                {
                    _ = SendSingleEventAsync(eventData);
                }
                
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in event sender: {ex.Message}");
            }
        }
        
        private static async Task SendSingleEventAsync(object eventData)
        {
            try
            {
                var json = JsonSerializer.Serialize(eventData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                
                var response = await _httpClient.PostAsync(_serverUrl + "ingest", content);
                
                if (response.IsSuccessStatusCode)
                {
                    Interlocked.Increment(ref _sentEvents);
                }
                else
                {
                    Interlocked.Increment(ref _failedEvents);
                    Console.WriteLine($"Failed to send event: HTTP {response.StatusCode}");
                }
                
            }
            catch (Exception ex)
            {
                Interlocked.Increment(ref _failedEvents);
                Console.WriteLine($"Exception sending event: {ex.Message}");
            }
        }
        
        private static void FlushEvents()
        {
            while (_eventQueue.TryDequeue(out var eventData))
            {
                try
                {
                    SendSingleEventAsync(eventData).Wait(TimeSpan.FromSeconds(5));
                }
                catch
                {
                    // Ignore errors during flush
                }
            }
        }
        
        private static void PerformHealthCheck(object state)
        {
            try
            {
                var process = Process.GetCurrentProcess();
                var healthData = new Dictionary<string, object>
                {
                    ["memory_working_set"] = process.WorkingSet64,
                    ["memory_private"] = process.PrivateMemorySize64,
                    ["cpu_time_ms"] = process.TotalProcessorTime.TotalMilliseconds,
                    ["thread_count"] = process.Threads.Count,
                    ["gc_gen0"] = GC.CollectionCount(0),
                    ["gc_gen1"] = GC.CollectionCount(1),
                    ["gc_gen2"] = GC.CollectionCount(2),
                    ["queue_size"] = _eventQueue.Count
                };
                
                CaptureEvent("health_check", healthData);
                
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Health check failed: {ex.Message}");
            }
        }
        
        private static string GenerateTraceId()
        {
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var random = Guid.NewGuid().ToString("N")[..8];
            return $"req_{random}_{timestamp}";
        }
        
        private static Dictionary<string, object> GetRuntimeInfo()
        {
            var process = Process.GetCurrentProcess();
            
            return new Dictionary<string, object>
            {
                ["memory_working_set"] = process.WorkingSet64,
                ["memory_private"] = process.PrivateMemorySize64,
                ["thread_count"] = process.Threads.Count,
                ["gc_memory"] = GC.GetTotalMemory(false)
            };
        }
        
        private static List<string> GetStackTrace(Exception exception)
        {
            var stackTrace = new List<string>();
            var trace = new StackTrace(exception, true);
            var frameCount = Math.Min(trace.FrameCount, _config.MaxStackFrames);
            
            for (int i = 0; i < frameCount; i++)
            {
                var frame = trace.GetFrame(i);
                var method = frame.GetMethod();
                var fileName = frame.GetFileName();
                var lineNumber = frame.GetFileLineNumber();
                
                var frameString = $"{method?.DeclaringType?.Name}.{method?.Name}";
                if (!string.IsNullOrEmpty(fileName))
                {
                    frameString += $" in {System.IO.Path.GetFileName(fileName)}:line {lineNumber}";
                }
                
                stackTrace.Add(frameString);
            }
            
            return stackTrace;
        }
    }
}