export type CustomerSessionTokens = {
  accessToken: string;
  refreshToken: string;
  customerId: string;
  customerName: string;
};

export type CustomerAuthResult = CustomerSessionTokens;