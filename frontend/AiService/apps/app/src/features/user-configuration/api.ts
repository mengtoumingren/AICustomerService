import { authenticatedRequestJson } from "../../lib/http";

export type ConfigurationEntryDto = {
  key: string;
  value: string;
  type: string;
  service: string;
  description: string;
};

export type UserConfigurationDto = {
  userId: string;
  configurations: ConfigurationEntryDto[];
};

export function getUserConfiguration(): Promise<UserConfigurationDto> {
  return authenticatedRequestJson<UserConfigurationDto>(
    "/identity-service/api/userconfiguration",
  );
}
