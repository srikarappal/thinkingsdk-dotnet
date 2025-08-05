using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ThinkingSDK;

namespace Examples
{
    /// <summary>
    /// Basic usage examples for ThinkingSDK .NET client
    /// </summary>
    class BasicUsage
    {
        static async Task Main(string[] args)
        {
            // Example 1: Simple setup
            BasicSetup();
            
            // Example 2: Configuration with custom settings
            ConfiguredSetup();
            
            // Example 3: Method instrumentation
            await MethodInstrumentation();
            
            // Example 4: Exception handling
            await ExceptionHandling();
            
            // Example 5: ASP.NET Core integration
            AspNetCoreIntegration();
            
            // Wait a bit to let events send
            await Task.Delay(3000);
            
            // Cleanup
            ThinkingSDK.ThinkingSDK.Stop();
        }
        
        /// <summary>
        /// Example 1: Basic setup with automatic trace ID
        /// </summary>
        static void BasicSetup()
        {
            Console.WriteLine("=== Basic Setup ===");
            
            // Start ThinkingSDK - this is all you need!
            ThinkingSDK.ThinkingSDK.Start(
                "order-service",            // Service name
                "sk_live_XXXX",            // API key
                "http://localhost:8000"     // Server URL
            );
            
            // Your business logic continues normally
            ProcessOrder("ORD-456", 125.75m);
            
            // SDK automatically captures events and sends them to the server
            Console.WriteLine("Stats: " + string.Join(", ", 
                ThinkingSDK.ThinkingSDK.GetStats().Select(kvp => $"{kvp.Key}: {kvp.Value}")));
        }
        
        /// <summary>
        /// Example 2: Configuration with custom settings
        /// </summary>
        static void ConfiguredSetup()
        {
            Console.WriteLine("\n=== Configured Setup ===");
            
            // Create custom configuration
            var config = ThinkingSDKConfig.ForDevelopment();
            config.SamplingRate = 0.7; // Sample 70% of events
            config.CaptureArguments = true;
            
            // Start with custom trace ID and configuration
            ThinkingSDK.ThinkingSDK.Start(
                "inventory-service",
                "sk_live_XXXX",
                "http://localhost:8000",
                "req_dotnet_789",           // Custom trace ID
                config                      // Custom configuration
            );
            
            // Your code runs normally
            CheckInventory("ITEM-123");
        }
        
        /// <summary>
        /// Example 3: Method instrumentation
        /// </summary>
        static async Task MethodInstrumentation()
        {
            Console.WriteLine("\n=== Method Instrumentation ===");
            
            // Instrument a synchronous method
            var taxAmount = ThinkingSDK.ThinkingSDK.InstrumentMethod("calculate_tax", () =>
            {
                return CalculateTax(100.0m, 0.08m);
            });
            
            Console.WriteLine($"Tax amount: {taxAmount}");
            
            // Instrument an async method
            var userData = await ThinkingSDK.ThinkingSDK.InstrumentMethodAsync("fetch_user_data", async () =>
            {
                return await FetchUserDataAsync(456);
            });
            
            Console.WriteLine($"User data: ID={userData.Id}, Name={userData.Name}");
        }
        
        /// <summary>
        /// Example 4: Exception handling and custom events
        /// </summary>
        static async Task ExceptionHandling()
        {
            Console.WriteLine("\n=== Exception Handling ===");
            
            try
            {
                // This will throw an exception
                await RiskyOperationAsync();
                
            }
            catch (Exception ex)
            {
                // Capture custom event with exception context
                ThinkingSDK.ThinkingSDK.CaptureEvent("business_logic_error", new Dictionary<string, object>
                {
                    ["operation"] = "risky_operation_async",
                    ["user_id"] = "789",
                    ["severity"] = "high",
                    ["retry_count"] = 3
                }, ex);
                
                Console.WriteLine("Exception captured and sent to ThinkingSDK");
            }
            
            // Capture custom business events
            ThinkingSDK.ThinkingSDK.CaptureEvent("inventory_updated", new Dictionary<string, object>
            {
                ["item_id"] = "ITEM-456",
                ["old_quantity"] = 50,
                ["new_quantity"] = 45,
                ["reason"] = "sale"
            });
        }
        
        /// <summary>
        /// Example 5: ASP.NET Core integration pattern
        /// </summary>
        static void AspNetCoreIntegration()
        {
            Console.WriteLine("\n=== ASP.NET Core Integration Pattern ===");
            
            // In a real ASP.NET Core app, you would do this in Program.cs or Startup.cs
            
            // 1. Add ThinkingSDK to services (in ConfigureServices)
            Console.WriteLine("1. Configure ThinkingSDK in Program.cs:");
            Console.WriteLine("   ThinkingSDK.Start(\"web-api\", \"sk_live_XXXX\", \"http://localhost:8000\");");
            
            // 2. Create middleware to set trace ID per request
            Console.WriteLine("2. Add middleware to extract/generate trace ID per request");
            
            // 3. Use in controllers
            Console.WriteLine("3. Use instrumentation in controllers:");
            
            // Simulate controller action
            SimulateControllerAction("api/products/123");
        }
        
        // Helper methods for examples
        
        static void ProcessOrder(string orderId, decimal amount)
        {
            Console.WriteLine($"Processing order: {orderId} for ${amount}");
            
            // Simulate order processing
            Task.Delay(50).Wait();
            
            // Capture business event
            ThinkingSDK.ThinkingSDK.CaptureEvent("order_processed", new Dictionary<string, object>
            {
                ["order_id"] = orderId,
                ["amount"] = amount,
                ["currency"] = "USD",
                ["status"] = "completed"
            });
        }
        
        static void CheckInventory(string itemId)
        {
            Console.WriteLine($"Checking inventory for item: {itemId}");
            
            // Simulate inventory check
            var quantity = new Random().Next(0, 100);
            
            ThinkingSDK.ThinkingSDK.CaptureEvent("inventory_checked", new Dictionary<string, object>
            {
                ["item_id"] = itemId,
                ["quantity"] = quantity,
                ["in_stock"] = quantity > 0
            });
        }
        
        static decimal CalculateTax(decimal amount, decimal rate)
        {
            return amount * rate;
        }
        
        static async Task<UserData> FetchUserDataAsync(int userId)
        {
            // Simulate async database call
            await Task.Delay(75);
            
            return new UserData
            {
                Id = userId,
                Name = "Alice Johnson",
                Email = "alice@example.com"
            };
        }
        
        static async Task RiskyOperationAsync()
        {
            // Simulate async operation that fails
            await Task.Delay(30);
            throw new InvalidOperationException("Database connection timeout after 30 seconds");
        }
        
        static void SimulateControllerAction(string endpoint)
        {
            Console.WriteLine($"Simulating controller action: {endpoint}");
            
            // In a real controller, you might do:
            var result = ThinkingSDK.ThinkingSDK.InstrumentMethod("get_product", () =>
            {
                // Business logic here
                return new { id = 123, name = "Sample Product", price = 29.99 };
            });
            
            Console.WriteLine($"Controller result: {result}");
        }
        
        // Helper classes
        public class UserData
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
        }
    }
}