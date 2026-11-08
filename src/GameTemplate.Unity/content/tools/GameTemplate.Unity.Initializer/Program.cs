using GameTemplate.Unity.Initializer;

try
{
    await UnityProjectInitializer.RunAsync();
    return 0;
}
catch (Exception exception)
{
    Console.Error.WriteLine($"Unity project initialization failed: {exception.Message}");
    return 1;
}
