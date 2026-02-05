using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using System.ComponentModel;


var builder = Kernel.CreateBuilder();
//set AI model
builder.AddGoogleAIGeminiChatCompletion(
    modelId: "gemini-2.5-flash",
    apiKey: Environment.GetEnvironmentVariable("GOOGLE_API_KEY")
        ?? throw new InvalidOperationException("GOOGLE_API_KEY environment variable is not set"));
//register plugin
builder.Plugins.AddFromType<MyToolsPlugin>();

var history = new ChatHistory();
history.AddUserMessage("My name is PP, I am a everyday-life little assistance, to help get all some info such as weather, time etc...");

var kernel = builder.Build();

var arguments = new KernelArguments(new PromptExecutionSettings
{
    FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
});

arguments.Add("history", history);

var prompt = @"
    {{$history}}
    User: {{$input}}
";

//PromptExecutionSettings settings = new()
//{
//    FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
//};

//var result = await kernel.InvokePromptAsync("Current system date time", new(settings));

var result = await kernel.InvokePromptAsync(prompt, new KernelArguments(arguments)
{
    ["input"] = "Current system date time"
});

//add messages to history
history.AddUserMessage("What is the current system date time?");
history.AddAssistantMessage(result.ToString());

Console.WriteLine(result);


public class MyToolsPlugin
{
    [KernelFunction] // essential: 
    [Description("Get the current weather of a selected city.")] // Description attribute added, used to tell AI when to use this function
    public string GetWeather([Description("city name")]string city)
    {
        // Dummy implementation for illustration
        return city == "Edmonton" ? "Sunny, 25 C" : "Cloudy, 16 C";
    }

    [KernelFunction]
    [Description("Get the current system date time")]
    public string GetTime() => DateTime.Now.ToString("yyyy-MM-dd HH:mm");
}

