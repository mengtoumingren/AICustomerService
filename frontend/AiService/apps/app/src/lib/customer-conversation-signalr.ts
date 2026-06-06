import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  HttpTransportType,
  type IRetryPolicy,
  LogLevel,
} from "@microsoft/signalr";

import { ensureCustomerSessionTokens, getCustomerSessionTokens } from "../auth/customer-session";

type CustomerConversationConnectionOptions = {
  appId: string;
  conversationSessionId: string;
  onMessage: (payload: string) => void;
  onStateChange?: (state: HubConnectionState) => void;
  signal?: AbortSignal;
};

const INITIAL_CONNECT_RETRY_DELAY_MS = 3000;
const SIGNALR_LOG_PREFIX = "[customer-signalr]";
const CONTINUOUS_RETRY_POLICY: IRetryPolicy = {
  nextRetryDelayInMilliseconds: () => INITIAL_CONNECT_RETRY_DELAY_MS,
};

function buildHubUrl() {
  const gatewayBaseUrl =
    (import.meta.env.VITE_GATEWAY_BASE_URL as string | undefined)?.replace(/\/$/, "") ??
    "";

  const hubPath = "/conversation-service/hubs/conversations";

  return gatewayBaseUrl ? `${gatewayBaseUrl}${hubPath}` : hubPath;
}

export async function createCustomerConversationConnection(
  options: CustomerConversationConnectionOptions,
) {
  console.info(SIGNALR_LOG_PREFIX, "create connection", {
    appId: options.appId,
    conversationSessionId: options.conversationSessionId,
    hasAccessToken: Boolean(getCustomerSessionTokens()?.accessToken),
  });

  const connection = new HubConnectionBuilder()
    .withUrl(buildHubUrl(), {
      accessTokenFactory: async () => (await ensureCustomerSessionTokens())?.accessToken ?? "",
      transport: HttpTransportType.LongPolling,
    })
    .withAutomaticReconnect(CONTINUOUS_RETRY_POLICY)
    .configureLogging(LogLevel.Warning)
    .build();

  connection.on("ConversationMessage", options.onMessage);

  async function joinGroups() {
    await connection.invoke("JoinApplicationAsync", options.appId);
    await connection.invoke("JoinSessionAsync", options.conversationSessionId);
  }

  connection.onreconnecting(() => {
    console.warn(SIGNALR_LOG_PREFIX, "reconnecting", {
      appId: options.appId,
      conversationSessionId: options.conversationSessionId,
    });
    options.onStateChange?.(HubConnectionState.Reconnecting);
  });

  connection.onreconnected(async () => {
    console.info(SIGNALR_LOG_PREFIX, "reconnected", {
      appId: options.appId,
      conversationSessionId: options.conversationSessionId,
      connectionId: connection.connectionId,
    });
    options.onStateChange?.(HubConnectionState.Connected);
    await joinGroups();
  });

  connection.onclose(() => {
    console.warn(SIGNALR_LOG_PREFIX, "closed", {
      appId: options.appId,
      conversationSessionId: options.conversationSessionId,
      state: connection.state,
    });
    options.onStateChange?.(HubConnectionState.Disconnected);
  });

  while (!options.signal?.aborted) {
    try {
      console.info(SIGNALR_LOG_PREFIX, "starting", {
        appId: options.appId,
        conversationSessionId: options.conversationSessionId,
      });
      await connection.start();
      console.info(SIGNALR_LOG_PREFIX, "started", {
        appId: options.appId,
        conversationSessionId: options.conversationSessionId,
        connectionId: connection.connectionId,
        state: connection.state,
      });
      options.onStateChange?.(connection.state);
      await joinGroups();
      console.info(SIGNALR_LOG_PREFIX, "joined groups", {
        appId: options.appId,
        conversationSessionId: options.conversationSessionId,
        connectionId: connection.connectionId,
      });
      return connection;
    } catch (error) {
      console.error(SIGNALR_LOG_PREFIX, "start failed", {
        appId: options.appId,
        conversationSessionId: options.conversationSessionId,
        state: connection.state,
        error,
      });

      if (connection.state !== HubConnectionState.Disconnected) {
        await connection.stop().catch(() => undefined);
      }

      if (options.signal?.aborted) {
        break;
      }

      options.onStateChange?.(HubConnectionState.Disconnected);

      await new Promise<void>((resolve) => {
        const timeoutId = window.setTimeout(() => {
          options.signal?.removeEventListener("abort", handleAbort);
          resolve();
        }, INITIAL_CONNECT_RETRY_DELAY_MS);

        function handleAbort() {
          window.clearTimeout(timeoutId);
          options.signal?.removeEventListener("abort", handleAbort);
          resolve();
        }

        options.signal?.addEventListener("abort", handleAbort, { once: true });
      });

      if (options.signal?.aborted) {
        break;
      }

      continue;
    }
  }

  await connection.stop().catch(() => undefined);

  throw new DOMException("Connection aborted", "AbortError");
}

export async function disposeCustomerConversationConnection(connection: HubConnection | null) {
  if (!connection) {
    return;
  }

  console.info(SIGNALR_LOG_PREFIX, "dispose connection", {
    connectionId: connection.connectionId,
    state: connection.state,
  });
  await connection.stop();
}