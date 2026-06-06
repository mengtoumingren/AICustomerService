export type LoginPayload = {
  account: string;
  password: string;
};

export type RegisterPayload = {
  account: string;
  username: string;
  email: string;
  password: string;
};

export type TokenPair = {
  accessToken: string;
  refreshToken: string;
};

export type AuthUser = {
  id: string;
  account: string;
  username: string;
  email: string;
  isActive: boolean;
  organization?: {
    organizationName?: string | null;
    country?: string | null;
    province?: string | null;
    city?: string | null;
    region?: string | null;
    postalCode?: string | null;
    address?: string | null;
  } | null;
};
