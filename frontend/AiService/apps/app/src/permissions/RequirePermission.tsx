import { usePermissions, type PermissionProviderProps } from "./context";

type RequirePermissionProps = {
  permission: string;
  fallback?: React.ReactNode;
  children: React.ReactNode;
};

export function RequirePermission({
  permission,
  fallback = null,
  children,
}: RequirePermissionProps) {
  const { has } = usePermissions();
  return has(permission) ? <>{children}</> : <>{fallback}</>;
}

export type { PermissionProviderProps };
export { PermissionProvider } from "./context";
export { usePermissions, useHasPermission } from "./context";
export { P } from "./permissions";
export { resolveRole } from "./roles";
export type {
  Permission,
  PermissionSet,
  RoleName,
  NavItem,
  NavGroup,
} from "./types";
