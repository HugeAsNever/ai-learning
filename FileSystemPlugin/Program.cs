using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.Google;
using System.ComponentModel;
using System.IO;

var builder = Kernel.CreateBuilder();
//set AI model
builder.AddGoogleAIGeminiChatCompletion(
    modelId: "gemini-2.5-flash",
    apiKey: Environment.GetEnvironmentVariable("GOOGLE_API_KEY") ?? throw new InvalidOperationException("GOOGLE_API_KEY environment variable is not set")
);
builder.Plugins.AddFromType<FileSystemPlugin>();
builder.Services.AddHttpClient("GeminiClient")
    .AddStandardResilienceHandler(options =>
    {
        //This will automatically wait and retry when it sees a 429
        options.Retry.MaxRetryAttempts = 3;
        options.Retry.Delay = TimeSpan.FromSeconds(2);
        options.Retry.BackoffType = Polly.DelayBackoffType.Exponential;
    });

var kernel = builder.Build();

//setting
var setting = new GeminiPromptExecutionSettings
{
    FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
};
var chatCompletion = kernel.GetRequiredService<IChatCompletionService>();

//string promptTemplate = @"
//    Instructions: You are a professional assistant. 
//    Please analyze the following content and respond ONLY in {{$target_language}}.


//    User Question: {{$input}}
//";

var history = new ChatHistory();
//var arg = new KernelArguments(setting)
//{
//    ["history"] = history,
//};

var userInput = "Please read the content of test.txt file and summarize it for me.";
history.AddUserMessage(userInput);
history.AddSystemMessage($"Change of plans: From now on, please respond in Chinese.");
//arg["input"] = userInput;

// Retry logic with exponential backoff for rate limiting
ChatMessageContent? result = null;
int maxRetries = 3;
int retryCount = 0;
int delayMs = 2000; // Start with 2 seconds

while (retryCount < maxRetries)
{
    try
    {
        result = await chatCompletion.GetChatMessageContentAsync(
            history,
            executionSettings: setting,
            kernel: kernel);
        break; // Success, exit retry loop
    }
    catch (HttpOperationException ex) when (ex.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
    {
        retryCount++;
        if (retryCount >= maxRetries)
        {
            Console.WriteLine($"Failed after {maxRetries} retries due to rate limiting.");
            throw;
        }
        
        Console.WriteLine($"Rate limit hit. Retrying in {delayMs}ms... (Attempt {retryCount}/{maxRetries})");
        await Task.Delay(delayMs);
        delayMs *= 2; // Exponential backoff
    }
}

history.AddUserMessage(userInput);
//var result = await kernel.InvokePromptAsync(promptTemplate, arg);
Console.WriteLine($"AI Response: {result}");

public class FileSystemPlugin
{
    //initial a root path
    private readonly string _safeRoot = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "MyData");

    public FileSystemPlugin()
    {
        // Ensure the root directory exists
        if (!Directory.Exists(_safeRoot))
        {
            Directory.CreateDirectory(_safeRoot);
        }
    }

    [KernelFunction]
    [Description("Read the local file from given path")]
    public async Task<string> ReadFileAsync([Description("file name, such as: notes.txt")] string fileName)
    {
        // incase AI using .. to access outside the safe root
        var safePath = Path.GetFileName(fileName);
        var fullPath = Path.Combine(_safeRoot, safePath);

        // Ensure the requested path is within the safe root directory
        if (!File.Exists(fullPath))
        {
            return $"Error: {fileName} not exist";
        }
        try
        {
            return await File.ReadAllTextAsync(fullPath);
        }
        catch (Exception ex)
        {
            return $"Failed to read file: {ex.Message}";
        }
    }
}