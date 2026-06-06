namespace Frameworks.ServiceCommunication;

public class ServiceAuthOptions
{
    public string ServiceName { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
}

public class RemoteServiceOptions
{
    public string RemoteServiceName { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    // BaseUrl if we don't go through Consul directly, but via Consul Discovery
}
