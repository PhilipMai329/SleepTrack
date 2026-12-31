// Connexion SignalR de la messagerie.
import { useEffect, useRef, useState } from 'react';
import { HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';
import { getToken } from '../api/client.js';
import { useMessagesMock } from '../api/messages.js';
import { subscribeMockHub } from '../api/messagesMock.js';

export default function useChatHub(onMessage, onReconnected) {
  const [status, setStatus] = useState('connecting');
  const callbacks = useRef({ onMessage, onReconnected });
  callbacks.current = { onMessage, onReconnected };

  useEffect(() => {
    if (useMessagesMock) {
      setStatus('connected');
      return subscribeMockHub((message) => callbacks.current.onMessage(message));
    }

    let connection;
    try {
      connection = new HubConnectionBuilder()
        .withUrl('/hubs/chat', { accessTokenFactory: () => getToken() ?? '' })
        .withAutomaticReconnect()
        .configureLogging(LogLevel.Warning)
        .build();
    } catch {
      setStatus('offline');
      return undefined;
    }

    connection.on('MessageReceived', (message) => callbacks.current.onMessage(message));
    connection.onreconnecting(() => setStatus('reconnecting'));
    connection.onreconnected(() => {
      setStatus('connected');
      callbacks.current.onReconnected?.();
    });
    connection.onclose(() => setStatus('offline'));

    let stopped = false;
    connection
      .start()
      .then(() => !stopped && setStatus('connected'))
      .catch(() => !stopped && setStatus('offline'));

    return () => {
      stopped = true;
      if (connection.state !== HubConnectionState.Disconnected) connection.stop();
    };
  }, []);

  return status;
}
