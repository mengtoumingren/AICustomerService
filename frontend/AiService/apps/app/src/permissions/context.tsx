import { createContext, useContext, useMemo, type PropsWithChildren } from "react";

import { RolePresets, resolveRole } from "./roles";
import type { Permission, PermissionSet, RoleName, UserPermissionOverrides } from "./types";

type PermissionContextValue = PermissionSet & {
  roleName: RoleName;
};

const PermissionContext = createContext<PermissionContextValue | null>(null);

export function usePermissions(): PermissionContextValue {
  const ctx = useContext(PermissionContext);
  if (!ctx) {
    throw new Error("usePermissions must be used within a PermissionProvider");
  }
  return ctx;
}

export function useHasPermission(permission: Permission): boolean {
  return usePermissions().has(permission);
}

export function buildPermissionSet(permissions: Permission[]): PermissionSet {
  const set = new Set(permissions);
  const isAll = permissions.length === 1 && permissions[0] === "*";
  return {
    has: (perm: Permission) => isAll || set.has(perm),
    hasAny: (...perms: Permission[]) => isAll || perms.some((p) => set.has(p)),
    hasAll: (...perms: Permission[]) => isAll || perms.every((p) => set.has(p)),
  };
}

export type PermissionProviderProps = PropsWithChildren<{
  isApplicationOwner: boolean;
  isAdmin: boolean;
  userOverrides?: UserPermissionOverrides;
}>;

export function PermissionProvider({
  children,
  isApplicationOwner,
  isAdmin,
  userOverrides,
}: PermissionProviderProps) {
  const value = useMemo<PermissionContextValue>(() => {
    const role = resolveRole(isApplicationOwner, isAdmin);
    const base = RolePresets[role];

    // Apply user-level overrides (reserved for future backend integration)
    const granted = userOverrides?.granted;
    const denied = userOverrides?.denied;

    let effective: Permission[];
    if (base.length === 1 && base[0] === "*") {
      // Owner with wildcard: overrides don't narrow wildcard
      effective = base;
    } else {
      effective = [...base, ...(granted ?? [])].filter(
        (p) => !denied?.includes(p),
      );
    }

    return {
      ...buildPermissionSet(effective),
      roleName: role,
    };
  }, [isApplicationOwner, isAdmin, userOverrides]);

  return (
    <PermissionContext.Provider value={value}>
      {children}
    </PermissionContext.Provider>
  );
}
