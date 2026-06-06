using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace Frameworks.Api;

public class ServiceNameRouteConvention(string serviceName) : IApplicationModelConvention
{
    public void Apply(ApplicationModel application)
    {
        foreach (var controller in application.Controllers)
        {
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
