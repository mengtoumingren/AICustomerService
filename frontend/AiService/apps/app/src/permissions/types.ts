export type Permission = string;

export type RoleName = "owner" | "admin" | "agent";

export type UserPermissionOverrides = {
  granted?: Permission[];
  denied?: Permission[];
};

export type PermissionSet = {
  has: (perm: Permission) => boolean;
  hasAny: (...perms: Permission[]) => boolean;
  hasAll: (...perms: Permission[]) => boolean;
};

export type NavItem = {
  id: string;
  label: string;
  description?: string;
  path?: string;
  active?: boolean;
  onSelect?: () => void;
  permission?: Permission;
  parentMatch?: boolean;
  children?: NavItem[];
};

export type NavGroup = {
  title: string;
  items: NavItem[];
};
