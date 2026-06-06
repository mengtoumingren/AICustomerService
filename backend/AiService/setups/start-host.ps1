param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("Identity.Host", "Teams.Host", "Applications.Host", "KnowledgeBase.Host", "Agents.Host", "Conversation.Host", "Portal.Host", "APIGateway","Auditlog.Host","Ticket.Host")]
    [string]$HostName,

    [ValidateSet("http", "https")]
    [string]$LaunchProfile = "http",

    [switch]$PrintOnly
)

$aiServiceRoot = Split-Path $PSScriptRoot -Parent
$servicesRoot = Join-Path $aiServiceRoot "services"

if ($HostName -eq "APIGateway") {
    $projectPath = Join-Path $aiServiceRoot "gateway/APIGateway/APIGateway.csproj"
    $relativeProjectPath = "backend/AiService/gateway/APIGateway/APIGateway.csproj"
}
else {
    $projectPath = Join-Path $servicesRoot "$HostName/$HostName.csproj"
    $relativeProjectPath = "backend/AiService/services/$HostName/$HostName.csproj"
}

if (-not (Test-Path $projectPath)) {
    throw "Project file not found: $projectPath"
}

$command = "dotnet run --project $relativeProjectPath --launch-profile $LaunchProfile"
$windowTitle = "$HostName [$LaunchProfile]"

if ($PrintOnly) {
    Write-Host $command
    return
}

$workspaceRoot = Split-Path (Split-Path $aiServiceRoot -Parent) -Parent

Write-Host "Starting $HostName with profile '$LaunchProfile'..."
Write-Host $command
Write-Host "Console title: $windowTitle"

$startupCommand = "`$Host.UI.RawUI.WindowTitle = '$windowTitle'; $command"

Start-Process pwsh -WorkingDirectory $workspaceRoot -ArgumentList @(
    "-NoExit",
    "-Command",
    $startupCommand
)