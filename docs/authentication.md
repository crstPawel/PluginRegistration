# Authentication

## Environment variables (recommended in Azure DevOps)

The tool supports **four authentication methods**:

| Method | Required variables | Best for |
|--------|-------------------|----------|
| **Client Secret** | `DATAVERSE_URL` + ClientId + ClientSecret + TenantId | Simple scenarios |
| **Certificate** | `DATAVERSE_URL` + `..._CLIENT_CERTIFICATE_PATH` + ClientId + TenantId | Better security |
| **Access Token** | `DATAVERSE_URL` + `DATAVERSE_ACCESS_TOKEN` | **Workload Identity Federation (WIF)** |
| **PowerPlatformSPN** | `BuildTools.*` from Power Platform Build Tools | Existing Power Platform service connections |

### Variable prefixes (priority order)

- `DATAVERSE_*`
- `POWERPLATFORM_*`
- `AZURE_*` (ClientId/Secret/Tenant/CertificatePath — Azure RM service connection)
- `BuildTools.*` / `BUILDTOOLS_*` (PowerPlatformSPN via `PowerPlatformSetConnectionVariables`)

### Azure DevOps Service Connection variables

**Azure Resource Manager** (`AzureCLI@2`):

- `AZURE_CLIENT_ID`
- `AZURE_CLIENT_SECRET`
- `AZURE_TENANT_ID`
- `AZURE_CLIENT_CERTIFICATE_PATH`
- `AZURE_CLIENT_CERTIFICATE_PASSWORD` (optional)

**Power Platform SPN** (`PowerPlatformSetConnectionVariables@2`):

| Pipeline variable | Env name (agent) | Maps to |
|-------------------|------------------|---------|
| `BuildTools.EnvironmentUrl` | `BUILDTOOLS_ENVIRONMENTURL` | URL |
| `BuildTools.ApplicationId` | `BUILDTOOLS_APPLICATIONID` | Client ID |
| `BuildTools.ClientSecret` | `BUILDTOOLS_CLIENTSECRET` | Client secret |
| `BuildTools.TenantId` | `BUILDTOOLS_TENANTID` | Tenant ID |
| `BuildTools.DataverseConnectionString` | `BUILDTOOLS_DATAVERSECONNECTIONSTRING` | Full connection string |

After `PowerPlatformSetConnectionVariables`, `pluginreg` picks these up automatically — no manual remapping required.

### Workload Identity Federation

```bash
export DATAVERSE_ACCESS_TOKEN=$(az account get-access-token --resource "$DATAVERSE_URL" --query accessToken -o tsv)
```

**Best practice (2025+):** prefer WIF (no long-lived secrets) and obtain the token in the pipeline.

See [azure-devops.md](azure-devops.md) for pipeline examples.

## Connection string

```
AuthType=ClientSecret;Url=https://org.crm4.dynamics.com;ClientId=<id>;ClientSecret=<secret>;TenantId=<tenant>
```

Pass via `--connection` / `-c` on any command, or set up env vars as in [connection.md](connection.md).
