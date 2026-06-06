import type {
  NavigationChildItem,
  NavigationGroup,
  NavigationItem,
} from "@aiservice/ui";

import type { NavGroup as AppNavGroup, NavItem, PermissionSet } from "./types";

function isNavItemVisible(item: NavItem, perm: PermissionSet): boolean {
  if (!item.permission) return true;
  if (item.parentMatch) {
    return (
      perm.has(item.permission) ||
      (item.children?.some((c) => c.permission && perm.has(c.permission)) ?? false)
    );
  }
  return perm.has(item.permission);
}

export function filterNavTree(
  groups: AppNavGroup[],
  perm: PermissionSet,
): AppNavGroup[] {
  return groups
    .map((group) => ({
      ...group,
      items: group.items
        .filter((item) => isNavItemVisible(item, perm))
        .map((item) => ({
          ...item,
          children: item.children?.filter((c) =>
            c.permission ? perm.has(c.permission) : true,
          ),
        })),
    }))
    .filter((group) => group.items.length > 0);
}

/** Converts internal NavGroup[] (with permission metadata) to AppShell's NavigationGroup[]. */
export function toNavigationGroups(
  groups: AppNavGroup[],
): NavigationGroup[] {
  return groups.map((group) => ({
    title: group.title,
    items: group.items.map(toNavigationItem),
  }));
}

function toNavigationItem(item: NavItem): NavigationItem {
  return {
    id: item.id,
    label: item.label,
    description: item.description ?? "",
    active: item.active,
    onSelect: item.onSelect,
    children: item.children?.map(
      (c): NavigationChildItem => ({
        id: c.id,
        label: c.label,
        active: c.active,
        onSelect: c.onSelect,
      }),
    ),
  };
}

export { P } from "./permissions";
