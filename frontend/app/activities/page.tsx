'use client';

import { useEffect, useState } from 'react';
import { Hammer, GitCommit, Clock, XCircle, Coffee } from 'lucide-react';
import Header from '@/components/Header';
import { getHub } from '@/lib/signalr';
import { activityLabel, formatTime, timeAgo } from '@/lib/format';

type LiveActivity = {
  id?: string;
  user_id: string;
  full_name: string;
  kind: string;
  solution?: string | null;
  project?: string | null;
  target?: string | null;
  at: string;
};

export default function ActivitiesPage() {
  const [items, setItems] = useState<LiveActivity[]>([]);
  const [connected, setConnected] = useState(false);

  useEffect(() => {
    let hub: any;
    (async () => {
      try {
        hub = await getHub();
        setConnected(true);
        const push = (a: LiveActivity) => setItems(prev => [a, ...prev].slice(0, 200));
        hub.on('activity', push);
        hub.on('build_completed', (b: any) => push({
          ...b, kind: b.succeeded ? 'build_succeeded' : 'build_failed',
        }));
        hub.on('developer_online', (e: any) => push({ ...e, kind: 'session_started' }));
        hub.on('developer_offline', (e: any) => push({ ...e, kind: 'session_ended' }));
      } catch { /* hub will reconnect */ }
    })();
    return () => {
      if (hub) {
        hub.off('activity'); hub.off('build_completed');
        hub.off('developer_online'); hub.off('developer_offline');
      }
    };
  }, []);

  return (
    <>
      <Header title="Activity feed">
        <span className={`badge ${connected ? 'badge-online' : 'badge-offline'}`}>
          {connected ? 'LIVE' : 'CONNECTING...'}
        </span>
      </Header>
      <main className="flex-1 p-6">
        <div className="card overflow-hidden">
          {items.length === 0 ? (
            <div className="p-10 text-center text-sm text-slate-500">
              Waiting for live events. As developers work in Visual Studio, their activity shows up here in real time.
            </div>
          ) : (
            <ul className="max-h-[80vh] divide-y divide-slate-200 overflow-y-auto dark:divide-slate-800">
              {items.map((a, i) => (
                <li key={`${a.id ?? i}-${a.at}`} className="flex items-center justify-between px-5 py-3 text-sm">
                  <div className="flex items-center gap-3">
                    <Icon kind={a.kind} />
                    <div>
                      <div><span className="font-medium">{a.full_name}</span> · {activityLabel(a.kind)}</div>
                      <div className="text-xs text-slate-500">
                        {a.project && <span>{a.project}</span>}
                        {a.target && <span> · {a.target}</span>}
                        {!a.project && a.solution && <span>{a.solution}</span>}
                      </div>
                    </div>
                  </div>
                  <div className="text-xs text-slate-500" title={formatTime(a.at)}>{timeAgo(a.at)}</div>
                </li>
              ))}
            </ul>
          )}
        </div>
      </main>
    </>
  );
}

function Icon({ kind }: { kind: string }) {
  const cls = 'h-4 w-4';
  if (kind === 'build_succeeded') return <Hammer className={`${cls} text-emerald-500`} />;
  if (kind === 'build_failed') return <XCircle className={`${cls} text-red-500`} />;
  if (kind === 'git_commit') return <GitCommit className={`${cls} text-violet-500`} />;
  if (kind === 'idle_started') return <Coffee className={`${cls} text-amber-500`} />;
  return <Clock className={`${cls} text-slate-500`} />;
}
