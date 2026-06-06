param(
    [ValidateSet("http", "https")]
    [string]$LaunchProfile = "http",

    [switch]$PrintOnly
)

$hostNames = @(
    "APIGateway",
    "Identity.Host",
    "Teams.Host",
    "Applications.Host",
    "KnowledgeBase.Host",
    "Agents.Host",
    "Conversation.Host",
    "Ticket.Host",
    "Portal.Host",
    "Auditlog.Host"
)

$startHostScript = Join-Path $PSScriptRoot "start-host.ps1"

if (-not (Test-Path $startHostScript)) {
    throw "Script not found: $startHostScript"
}

foreach ($hostName in $hostNames) {
    if ($PrintOnly) {
        & $startHostScript -HostName $hostName -LaunchProfile $LaunchProfile -PrintOnly
        continue
    }

    & $startHostScript -HostName $hostName -LaunchProfile $LaunchProfile
}