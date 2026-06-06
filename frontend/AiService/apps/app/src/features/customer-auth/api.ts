import { requestJson } from "../../lib/http";
import type { CustomerAuthResult } from "../../auth/customer-types";

export type ClientLoginAuthRequestPayload = {
  appId: string;
  credentialCode: string;
  signature: string;
};

export async function authenticateClient(payload: ClientLoginAuthRequestPayload) {
  return requestJson<CustomerAuthResult>("/applications-service/api/client-auth/login", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}