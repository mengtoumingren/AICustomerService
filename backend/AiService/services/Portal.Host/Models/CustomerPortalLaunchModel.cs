using System.ComponentModel.DataAnnotations;

namespace Portal.Host.Models;

public class CustomerPortalLaunchModel
{
    [Required]
    [Display(Name = "账号")]
    public string Account { get; set; } = string.Empty;

    [Required]
    [Display(Name = "用户名")]
    public string UserName { get; set; } = string.Empty;

    [Required]
    [Display(Name = "应用编码")]
    public string AppId { get; set; } = string.Empty;

    [Display(Name = "凭证编号")]
    public string? CredentialCode { get; set; }

    [Display(Name = "客户端密钥")]
    public string? ClientSecret { get; set; }

    [Display(Name = "客户页面地址")]
    public string? ClientPageBaseUrl { get; set; }
}
