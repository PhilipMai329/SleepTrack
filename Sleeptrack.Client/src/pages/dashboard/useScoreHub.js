// Connexion SignalR des scores.
import { useEffect, useRef, useState } from 'react';
import { HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';
import { getToken } from '../../api/client.js';

export default function useScoreHub(onScoreUpdated) {
  const [status, setStatus] = useState('connecting');
  const callback = useRef(onScoreUpdated);
  callback.current = onScoreUpdated;

  useEffect(() => {
    const connection = new HubConnectionBuilder()
      .withUrl('/hubs/score', { accessTokenFactory: () => getToken() ?? '' })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    connection.on('ScoreUpdated', (update) => callback.current(update));
    connection.onreconnecting(() => setStatus('reconnecting'));
    connection.onreconnected(() => {
      setStatus('connected');
      callback.current(null);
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
