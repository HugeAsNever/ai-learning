//initial Kernel engine
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.Google;

var builder = Kernel.CreateBuilder();

//set AI model
builder.AddGoogleAIGeminiChatCompletion(
    modelId: "gemini-2.5-flash",
    apiKey: Environment.GetEnvironmentVariable("GOOGLE_API_KEY")
        ?? throw new InvalidOperationException("GOOGLE_API_KEY environment variable is not set"));

var kernel = builder.Build();

//set chat service
var chat = kernel.GetRequiredService<IChatCompletionService>();
var history = new ChatHistory("Hello, you are a .net helper");

Console.WriteLine("Gemini ready for prompt:");

while (true)
{
    Console.Write("User: ");
    var userInput = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(userInput)) 
        break;
    history.AddUserMessage(userInput);

    var response = await chat.GetChatMessageContentAsync(history);

    Console.WriteLine($"Gemini: {response}");
    history.AddAssistantMessage(response.Content!);
}