using System;
using System.Collections.Generic;

namespace PluginRegistration.Tool.Cli;

internal static class ConnectionValidation
{
    public static bool TryValidate(string? connection, out string errorMessage)
    {
        if (!string.IsNullOrWhiteSpace(connection))
        {
            errorMessage = string.Empty;
            return true;
        }

        var missing = GetMissingEnvironmentVariables();
        if (missing.Count == 0)
        {
            errorMessage = string.Empty;
            return true;
        }

        errorMessage =
            "Dataverse connection is required. Provide --connection / -c or set environment variables for one of the supported auth methods:\n" +
            "  • Access token (DATAVERSE_ACCESS_TOKEN) — recommended with Workload Identity Federation\n" +
            "  • PowerPlatformSPN via PowerPlatformSetConnectionVariables (BuildTools.*)\n" +
            "  • Certificate (AZURE_CLIENT_CERTIFICATE_PATH + ClientId + TenantId)\n" +
            "  • Client secret (DATAVERSE_CLIENT_SECRET / AZURE_CLIENT_SECRET / BuildTools.ClientSecret + ClientId + TenantId)\n\n" +
            "Missing: " + string.Join(", ", missing) + ".";

        return false;
    }

    private static List<string> GetMissingEnvironmentVariables()
    {
        var missing = new List<string>();

        var hasUrl = HasAnyEnv(
            "DATAVERSE_URL",
            "POWERPLATFORM_ENVIRONMENT_URL",
            "BUILDTOOLS_ENVIRONMENTURL",
            "BuildTools.EnvironmentUrl");

        // Full connection string from Power Platform Build Tools (PowerPlatformSPN)
        bool hasBuildToolsConnectionString = HasAnyEnv(
            "DATAVERSE_CONNECTION_STRING",
            "BUILDTOOLS_DATAVERSECONNECTIONSTRING",
            "BuildTools.DataverseConnectionString");

        if (hasBuildToolsConnectionString)
        {
            // Complete connection string is sufficient (includes URL + credentials)
            return missing;
        }

        if (!hasUrl)
        {
            missing.Add("DATAVERSE_URL (or POWERPLATFORM_ENVIRONMENT_URL or BuildTools.EnvironmentUrl)");
        }

        // Check for any complete authentication method supported
        bool hasAccessToken = HasAnyEnv("DATAVERSE_ACCESS_TOKEN", "POWERPLATFORM_ACCESS_TOKEN");

        bool hasClientId = HasAnyEnv(
            "DATAVERSE_CLIENT_ID",
            "POWERPLATFORM_CLIENT_ID",
            "AZURE_CLIENT_ID",
            "BUILDTOOLS_APPLICATIONID",
            "BuildTools.ApplicationId");

        bool hasClientSecret = HasAnyEnv(
            "DATAVERSE_CLIENT_SECRET",
            "POWERPLATFORM_CLIENT_SECRET",
            "AZURE_CLIENT_SECRET",
            "BUILDTOOLS_CLIENTSECRET",
            "BuildTools.ClientSecret");

        bool hasCertificate = HasAnyEnv(
            "DATAVERSE_CLIENT_CERTIFICATE_PATH",
            "POWERPLATFORM_CLIENT_CERTIFICATE_PATH",
            "AZURE_CLIENT_CERTIFICATE_PATH");

        bool hasTenantId = HasAnyEnv(
            "DATAVERSE_TENANT_ID",
            "POWERPLATFORM_TENANT_ID",
            "AZURE_TENANT_ID",
            "BUILDTOOLS_TENANTID",
            "BuildTools.TenantId");

        if (hasAccessToken)
        {
            // Access token is sufficient (great for WIF)
            return missing; // URL already checked above
        }

        if (hasCertificate)
        {
            // Certificate auth needs ClientId + TenantId (password optional)
            if (!hasClientId)
                missing.Add("ClientId (DATAVERSE_CLIENT_ID / AZURE_CLIENT_ID / BuildTools.ApplicationId) for certificate auth");
            if (!hasTenantId)
                missing.Add("TenantId (DATAVERSE_TENANT_ID / AZURE_TENANT_ID / BuildTools.TenantId) for certificate auth");
            return missing;
        }

        // Default: secret-based auth (classic, Azure RM, or PowerPlatformSPN / BuildTools.*)
        if (!hasClientId)
            missing.Add("DATAVERSE_CLIENT_ID (or POWERPLATFORM_CLIENT_ID / AZURE_CLIENT_ID / BuildTools.ApplicationId)");

        if (!hasClientSecret)
            missing.Add("DATAVERSE_CLIENT_SECRET (or POWERPLATFORM_CLIENT_SECRET / AZURE_CLIENT_SECRET / BuildTools.ClientSecret)");

        if (!hasTenantId)
            missing.Add("DATAVERSE_TENANT_ID (or POWERPLATFORM_TENANT_ID / AZURE_TENANT_ID / BuildTools.TenantId)");

        return missing;
    }

    private static bool HasAnyEnv(params string[] names)
    {
        foreach (var name in names)
        {
            if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(name)))
            {
                return true;
            }
        }

        return false;
    }
}
