using System;
using System.Collections.Generic;

namespace ThinkingSDK
{
    /// <summary>
    /// Configuration class for ThinkingSDK .NET client
    /// </summary>
    public class ThinkingSDKConfig
    {
        // Default configuration values
        public const int DefaultQueueSize = 10000;
        public const int DefaultBatchSize = 50;
        public const int DefaultSendIntervalMs = 2000;
        public const int DefaultHttpTimeoutSeconds = 10;
        public const int DefaultHealthCheckIntervalMs = 30000;
        public const int DefaultMaxStackFrames = 10;
        public const double DefaultSamplingRate = 1.0;
        
        // Configuration properties
        public int QueueSize { get; set; } = DefaultQueueSize;
        public int BatchSize { get; set; } = DefaultBatchSize;
        public int SendIntervalMs { get; set; } = DefaultSendIntervalMs;
        public int HttpTimeoutSeconds { get; set; } = DefaultHttpTimeoutSeconds;
        public int HealthCheckIntervalMs { get; set; } = DefaultHealthCheckIntervalMs;
        public int MaxStackFrames { get; set; } = DefaultMaxStackFrames;
        public double SamplingRate { get; set; } = DefaultSamplingRate;
        public bool EnableAutoInstrumentation { get; set; } = false;
        public bool EnableMethodTiming { get; set; } = true;
        public bool EnableExceptionCapture { get; set; } = true;
        public bool EnableHealthChecks { get; set; } = true;
        public bool CaptureArguments { get; set; } = true;
        
        /// <summary>
        /// Create a new configuration with default values
        /// </summary>
        public ThinkingSDKConfig()
        {
            // Default constructor with default values
        }
        
        /// <summary>
        /// Validate configuration values
        /// </summary>
        public void Validate()
        {
            if (QueueSize <= 0)
                throw new ArgumentException("QueueSize must be greater than 0");
            
            if (BatchSize <= 0)
                throw new ArgumentException("BatchSize must be greater than 0");
            
            if (SendIntervalMs <= 0)
                throw new ArgumentException("SendIntervalMs must be greater than 0");
            
            if (HttpTimeoutSeconds <= 0)
                throw new ArgumentException("HttpTimeoutSeconds must be greater than 0");
            
            if (HealthCheckIntervalMs <= 0)
                throw new ArgumentException("HealthCheckIntervalMs must be greater than 0");
            
            if (MaxStackFrames <= 0)
                throw new ArgumentException("MaxStackFrames must be greater than 0");
            
            if (SamplingRate < 0.0 || SamplingRate > 1.0)
                throw new ArgumentException("SamplingRate must be between 0.0 and 1.0");
        }
        
        /// <summary>
        /// Convert configuration to dictionary for serialization
        /// </summary>
        public Dictionary<string, object> ToDictionary()
        {
            return new Dictionary<string, object>
            {
                ["queue_size"] = QueueSize,
                ["batch_size"] = BatchSize,
                ["send_interval_ms"] = SendIntervalMs,
                ["http_timeout_seconds"] = HttpTimeoutSeconds,
                ["health_check_interval_ms"] = HealthCheckIntervalMs,
                ["max_stack_frames"] = MaxStackFrames,
                ["sampling_rate"] = SamplingRate,
                ["auto_instrumentation_enabled"] = EnableAutoInstrumentation,
                ["method_timing_enabled"] = EnableMethodTiming,
                ["exception_capture_enabled"] = EnableExceptionCapture,
                ["health_checks_enabled"] = EnableHealthChecks,
                ["capture_arguments"] = CaptureArguments
            };
        }
        
        /// <summary>
        /// Create a configuration optimized for development
        /// </summary>
        public static ThinkingSDKConfig ForDevelopment()
        {
            return new ThinkingSDKConfig
            {
                SamplingRate = 1.0,
                EnableHealthChecks = true,
                EnableMethodTiming = true,
                EnableExceptionCapture = true,
                CaptureArguments = true,
                SendIntervalMs = 1000, // Faster sending for development
                BatchSize = 25 // Smaller batches for development
            };
        }
        
        /// <summary>
        /// Create a configuration optimized for production
        /// </summary>
        public static ThinkingSDKConfig ForProduction()
        {
            return new ThinkingSDKConfig
            {
                SamplingRate = 0.1, // Sample 10% of events
                EnableHealthChecks = true,
                EnableMethodTiming = false, // Disable to reduce overhead
                EnableExceptionCapture = true,
                CaptureArguments = false, // Don't capture arguments for security
                SendIntervalMs = 5000, // Less frequent sending
                BatchSize = 100, // Larger batches for efficiency
                QueueSize = 20000 // Larger queue for high throughput
            };
        }
        
        /// <summary>
        /// Create a configuration optimized for high performance
        /// </summary>
        public static ThinkingSDKConfig ForHighPerformance()
        {
            return new ThinkingSDKConfig
            {
                SamplingRate = 0.01, // Sample 1% of events
                EnableHealthChecks = false,
                EnableMethodTiming = false,
                EnableExceptionCapture = true, // Keep exception capture
                CaptureArguments = false,
                SendIntervalMs = 10000, // Very infrequent sending
                BatchSize = 200, // Large batches
                QueueSize = 50000, // Very large queue
                MaxStackFrames = 5 // Fewer stack frames
            };
        }
    }
}