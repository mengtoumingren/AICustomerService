using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace AllInOne.Host;

public class CombinedServiceNameRouteConvention : IApplicationModelConvention
{
    private static readonly Dictionary<string, string> NamespaceToServiceName = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Agents.Host.Controllers"] = "agents-service",
        ["Ticket.Host.Controllers"] = "ticket-service",
        ["Identity.Host.Controllers"] = "identity-service",
        ["Teams.Host.Controllers"] = "teams-service",
        ["Applications.Host.Controllers"] = "applications-service",
        ["Auditlog.Host.Controllers"] = "auditlog-service",
        ["Conversation.Host.Controllers"] = "conversation-service",
        ["KnowledgeBase.Host.Controllers"] = "knowledgebase-service",
        ["Portal.Host.Controllers"] = "portal-service",
    };

    public void Apply(ApplicationModel application)
    {
        foreach (var controller in application.Controllers)
        {
            var ns = controller.ControllerType.Namespace;
            if (ns == null) continue;

            // Walk up namespaces to find a match (e.g. "Agents.Host.Controllers" -> "Agents")
            string? serviceName = null;
            foreach (var (nsPrefix, sn) in NamespaceToServiceName)
            {
                if (ns.StartsWith(nsPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    serviceName = sn;
                    break;
                }
            }

            if (serviceName == null) continue;

            foreach (var selector in controller.Selectors)
            {
                if (selector.AttributeRouteModel?.Template != null)
                {
                    selector.AttributeRouteModel.Template =
                        $"{serviceName}/{selector.AttributeRouteModel.Template}";
                }
            }
        }
    }
}
