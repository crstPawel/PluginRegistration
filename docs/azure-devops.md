# Azure DevOps

Template: `templates/azure-pipelines-plugin-deploy.yml`

## Service Connections (recommended)

Use a service connection instead of storing secrets in Variable Groups.

Benefits:
- Credentials managed centrally in Azure DevOps
- Easy per-environment connections
- Workload Identity Federation support

Two connection types work with `pluginreg`:

| Type | How credentials reach the tool |
|------|--------------------------------|
| **Power Platform** (`PowerPlatformSPN`) | `PowerPlatformSetConnectionVariables` → `BuildTools.*` |
| **Azure Resource Manager** | `AzureCLI@2` → `AZURE_*` |

---

## PowerPlatformSPN (Power Platform Build Tools)

If you already use **Power Platform Build Tools** service connections, reuse them directly.

**Setup:**
1. Project Settings → Service connections → create **Power Platform** connection (Service Principal / `PowerPlatformSPN`)
2. Install extension [Power Platform Build Tools](https://marketplace.visualstudio.com/items?itemName=microsoft-IsvExpTools.PowerPlatform-BuildTools)
3. Run `PowerPlatformSetConnectionVariables@2` before `pluginreg`
4. `pluginreg` reads `BuildTools.*` automatically

```yaml
- task: PowerPlatformToolInstaller@2
  inputs:
    DefaultVersion: true

- task: PowerPlatformSetConnectionVariables@2
  displayName: Load PowerPlatformSPN credentials
  inputs:
    authenticationType: 'PowerPlatformSPN'
    PowerPlatformSPN: 'dataverse-dev-spn'   # Power Platform service connection

- script: |
    cd $(Pipeline.Workspace)/plugins
    pluginreg whoami
    pluginreg deploy --path . --package-path bin/Release --solution $(pluginSolution)
  displayName: Register plugins (via PowerPlatformSPN)
```

Variables set by the task (picked up by `pluginreg`):

| Variable | Purpose |
|----------|---------|
| `BuildTools.EnvironmentUrl` | Dataverse URL |
| `BuildTools.ApplicationId` | App (client) ID |
| `BuildTools.ClientSecret` | Client secret |
| `BuildTools.TenantId` | Entra tenant ID |
| `BuildTools.DataverseConnectionString` | Full connection string (optional path) |

You can also pass the connection string explicitly:

```yaml
- script: pluginreg whoami --connection "$(BuildTools.DataverseConnectionString)"
```

---

## Azure Resource Manager Service Connection

**Setup:**
1. Project Settings → Service connections → create **Azure Resource Manager** (e.g. `dataverse-dev-spn`)
2. Use `AzureCLI@2` with `azureSubscription`
3. Task sets `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET`, `AZURE_TENANT_ID`
4. `pluginreg` picks them up automatically (you still need `DATAVERSE_URL`)

### Client Secret or Certificate

```yaml
- task: AzureCLI@2
  displayName: Register plugins (DEV)
  inputs:
    azureSubscription: 'dataverse-dev-spn'
    scriptType: bash
    scriptLocation: inlineScript
    inlineScript: |
      cd $(Pipeline.Workspace)/plugins
      pluginreg whoami
      pluginreg deploy --path . --package-path bin/Release --solution $(pluginSolution)
  env:
    DATAVERSE_URL: $(DATAVERSE_URL)
```

Uses `AZURE_CLIENT_SECRET` or `AZURE_CLIENT_CERTIFICATE_PATH` depending on the connection.

### Workload Identity Federation (most secure)

```yaml
- task: AzureCLI@2
  displayName: Register plugins (WIF)
  inputs:
    azureSubscription: 'dataverse-dev-wif'
    scriptType: bash
    scriptLocation: inlineScript
    inlineScript: |
      export DATAVERSE_ACCESS_TOKEN=$(az account get-access-token \
        --resource "$DATAVERSE_URL" --query accessToken -o tsv)
      cd $(Pipeline.Workspace)/plugins
      pluginreg whoami
      pluginreg deploy --path . --package-path bin/Release --solution $(pluginSolution)
  env:
    DATAVERSE_URL: $(DATAVERSE_URL)
```

## Alternative — Variable Groups

```yaml
- script: |
    cd $(Pipeline.Workspace)/plugins
    pluginreg deploy --path . --package-path bin/Release --solution $(pluginSolution)
  displayName: Register plugins
  env:
    DATAVERSE_URL: $(DATAVERSE_URL)
    DATAVERSE_CLIENT_ID: $(DATAVERSE_CLIENT_ID)
    DATAVERSE_CLIENT_SECRET: $(DATAVERSE_CLIENT_SECRET)
    DATAVERSE_TENANT_ID: $(DATAVERSE_TENANT_ID)
```

## General setup

1. Service connection: **PowerPlatformSPN** or Azure RM (recommended)
2. Variable groups only if needed (e.g. solution name; URL is optional with PowerPlatformSPN)
3. Environments with approval gates
4. Publish tool to Azure Artifacts or install from NuGet

Full template: `templates/azure-pipelines-plugin-deploy.yml`.

Authentication details: [authentication.md](authentication.md).
