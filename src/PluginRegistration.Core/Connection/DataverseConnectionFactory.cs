using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk;

namespace PluginRegistration.Core.Connection;

public static class DataverseConnectionFactory
{
    public static IOrganizationService Connect(string? connectionString = null)
    {
        ServiceClient.MaxConnectionTimeout = TimeSpan.FromHours(1);

        // 1. Explicit connection string has highest priority
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            return ConnectWithConnectionString(connectionString);
        }

        var url = GetEnvironmentUrl();

        // 2. Access Token auth — best for Workload Identity Federation (WIF) + AzureCLI@2
        // Obtain token with: az account get-access-token --resource "$DATAVERSE_URL" --query accessToken -o tsv
        var accessToken = GetFirstEnv("DATAVERSE_ACCESS_TOKEN", "POWERPLATFORM_ACCESS_TOKEN");
        if (!string.IsNullOrWhiteSpace(accessToken) && !string.IsNullOrWhiteSpace(url))
        {
            return ConnectWithAccessToken(url, accessToken);
        }

        // 3. Ready-made connection string from Power Platform Build Tools
        //    (PowerPlatformSetConnectionVariables → BuildTools.DataverseConnectionString)
        var buildToolsConnectionString = GetFirstEnv(
            "DATAVERSE_CONNECTION_STRING",
            "BUILDTOOLS_DATAVERSECONNECTIONSTRING",
            "BuildTools.DataverseConnectionString");
        if (!string.IsNullOrWhiteSpace(buildToolsConnectionString))
        {
            return ConnectWithConnectionString(buildToolsConnectionString);
        }

        // 4. Connection-string based auth (ClientSecret or Certificate)
        // Supports Azure RM Service Connections (AZURE_*) and PowerPlatformSPN (BuildTools.*)
        var connStr = BuildConnectionStringFromEnvironment();
        return ConnectWithConnectionString(connStr);
    }

    private static IOrganizationService ConnectWithConnectionString(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new PluginRegistrationException("Connection string is required.");
        }

        var client = new ServiceClient(connectionString);

        if (!client.IsReady)
        {
            throw new PluginRegistrationException(
                $"Unable to connect to Dataverse: {client.LastError ?? client.LastException?.Message}");
        }

        return client;
    }

    private static IOrganizationService ConnectWithAccessToken(string url, string accessToken)
    {
        // Token provider: Func<string, Task<string>> according to the library (v1.2.x)
        // The single string parameter is typically the resource/scope.
        var client = new ServiceClient(
            new Uri(url),
            _ => Task.FromResult(accessToken),
            useUniqueInstance: false,
            logger: null!);

        if (!client.IsReady)
        {
            throw new PluginRegistrationException(
                $"Unable to connect to Dataverse using access token: {client.LastError ?? client.LastException?.Message}");
        }

        return client;
    }

    /// <summary>
    /// Builds a connection string from environment variables.
    /// Supports classic secrets, certificates, Azure RM Service Connections (AZURE_*),
    /// and Power Platform Build Tools PowerPlatformSPN (BuildTools.*).
    /// </summary>
    public static string BuildConnectionStringFromEnvironment()
    {
        var url = GetEnvironmentUrl();

        var clientId = GetClientId();
        var tenantId = GetTenantId();

        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(tenantId))
        {
            throw new PluginRegistrationException(
                "Missing required environment variables. Need environment URL + ClientId + TenantId " +
                "(from DATAVERSE_*, POWERPLATFORM_*, AZURE_*, or BuildTools.* / PowerPlatformSPN variables).");
        }

        // Certificate-based authentication (preferred over secret when available)
        var certPath = GetFirstEnv(
            "DATAVERSE_CLIENT_CERTIFICATE_PATH",
            "POWERPLATFORM_CLIENT_CERTIFICATE_PATH",
            "AZURE_CLIENT_CERTIFICATE_PATH");

        if (!string.IsNullOrWhiteSpace(certPath))
        {
            var certPassword = GetFirstEnv(
                "DATAVERSE_CLIENT_CERTIFICATE_PASSWORD",
                "POWERPLATFORM_CLIENT_CERTIFICATE_PASSWORD",
                "AZURE_CLIENT_CERTIFICATE_PASSWORD");

            if (string.IsNullOrWhiteSpace(certPassword))
            {
                // Many certs from Azure DevOps / pipelines have no password or empty
                certPassword = "";
            }

            return $"AuthType=Certificate;Url={url};ClientId={clientId};TenantId={tenantId};CertificateFile={certPath};CertificatePassword={certPassword}";
        }

        // Secret-based (classic, Azure RM, or PowerPlatformSPN via BuildTools.*)
        var clientSecret = GetClientSecret();

        if (string.IsNullOrWhiteSpace(clientSecret))
        {
            throw new PluginRegistrationException(
                "No authentication method found. Provide either:\n" +
                "  • Client secret (DATAVERSE_CLIENT_SECRET / AZURE_CLIENT_SECRET / BuildTools.ClientSecret), or\n" +
                "  • Certificate path (AZURE_CLIENT_CERTIFICATE_PATH), or\n" +
                "  • Access token (DATAVERSE_ACCESS_TOKEN) for Workload Identity Federation, or\n" +
                "  • BuildTools.DataverseConnectionString from PowerPlatformSetConnectionVariables.");
        }

        return $"AuthType=ClientSecret;Url={url};ClientId={clientId};ClientSecret={clientSecret};TenantId={tenantId}";
    }

    /// <summary>
    /// Environment URL from DATAVERSE_*, POWERPLATFORM_*, or PowerPlatformSPN (BuildTools.EnvironmentUrl).
    /// </summary>
    public static string? GetEnvironmentUrl() =>
        GetFirstEnv(
            "DATAVERSE_URL",
            "POWERPLATFORM_ENVIRONMENT_URL",
            "BUILDTOOLS_ENVIRONMENTURL",
            "BuildTools.EnvironmentUrl");

    /// <summary>
    /// Application (client) ID — includes BuildTools.ApplicationId from PowerPlatformSPN.
    /// </summary>
    public static string? GetClientId() =>
        GetFirstEnv(
            "DATAVERSE_CLIENT_ID",
            "POWERPLATFORM_CLIENT_ID",
            "AZURE_CLIENT_ID",
            "BUILDTOOLS_APPLICATIONID",
            "BuildTools.ApplicationId");

    /// <summary>
    /// Tenant ID — includes BuildTools.TenantId from PowerPlatformSPN.
    /// </summary>
    public static string? GetTenantId() =>
        GetFirstEnv(
            "DATAVERSE_TENANT_ID",
            "POWERPLATFORM_TENANT_ID",
            "AZURE_TENANT_ID",
            "BUILDTOOLS_TENANTID",
            "BuildTools.TenantId");

    /// <summary>
    /// Client secret — includes BuildTools.ClientSecret from PowerPlatformSPN.
    /// </summary>
    public static string? GetClientSecret() =>
        GetFirstEnv(
            "DATAVERSE_CLIENT_SECRET",
            "POWERPLATFORM_CLIENT_SECRET",
            "AZURE_CLIENT_SECRET",
            "BUILDTOOLS_CLIENTSECRET",
            "BuildTools.ClientSecret");

    private static string? GetFirstEnv(params string[] names)
    {
        foreach (var name in names)
        {
            var value = Environment.GetEnvironmentVariable(name);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }
        return null;
    }
}
