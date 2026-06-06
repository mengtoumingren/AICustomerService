namespace Applications.Host.Domain.Enums;

public enum ApplicationStatus
{
    Disabled = 0,
    Enabled = 1
}

public enum ApplicationMemberStatus
{
    Disabled = 0,
    Enabled = 1
}

public enum ServiceStatus
{
    Disabled = 0,  // 关闭服务（不会被派发工单）
    Enabled = 1,   // 开启服务（可被派发工单）
}