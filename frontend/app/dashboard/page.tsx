'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import { Activity, CheckCircle2, Clock, FolderKanban, GitCommit, Users, XCircle, Zap } from 'lucide-react';
import Header from '@/components/Header';
import PresenceDot from '@/components/PresenceDot';
import { api } from '@/lib/api';
import { getHub } from '@/lib/signalr';
import type { LiveDeveloper, TodayOverview, Presence } from '@/lib/types';
import { formatHM, formatMinutes, timeAgo } from '@/lib/format';

export default function DashboardPage() {
  const [overview, setOverview] = useState<TodayOverview | null>(null);
  const [devs, setDevs] = useState<LiveDeveloper[]>([]);
  const [loading, setLoading] = useState(true);

  async function refresh() {
    const [o, d] = await Promise.all([
      api.get<TodayOverview>('/api/dashboard/today'),
      api.get<LiveDeveloper[]>('/api/dashboard/live'),
    ]);
    setOverview(o);
    setDevs(d || []);
    setLoading(false);
  }

  useEffect(() => {
    refresh().catch(() => setLoading(false));
    const poll = setInterval(() => refresh().catch(() => {}), 15000);

    let hub: any;
    (async () => {
      try {
        hub = await getHub();
        hub.on('presence', () => refresh());
        hub.on('developer_online', () => refresh());
        hub.on('developer_offline', () => refresh());
        hub.on('heartbeat', () => refresh());
        hub.on('build_completed', () => refresh());
      } catch { /* hub will retry */ }
    })();

    return () => {
      clearInterval(poll);
      if (hub) {
        hub.off('presence'); hub.off('developer_online');
        hub.off('developer_offline'); hub.off('heartbeat');
        hub.off('build_completed');
      }
    };
  }, []);

  return (
    <>
      <Header title="Live dashboard" />
      <main className="flex-1 space-y-6 p-6">
        {loading && !overview && <div className="text-sm text-slate-500">Loading...</div>}

        {overview && (
          <section className="grid gap-4 md:grid-cols-2 lg:grid-cols-4">
            <Stat icon={<Users className="h-5 w-5 text-emerald-500" />} label="Online now"
              value={overview.online_now} sub={`${overview.idle_now} idle · ${overview.offline_now} offline`} />
            <Stat icon={<FolderKanban className="h-5 w-5 text-brand-500" />} label="Open projects"
              value={overview.open_projects} sub={`${overview.total_developers} devs total`} />
            <Stat icon={<Activity className="h-5 w-5 text-blue-500" />} label="Builds today"
              value={overview.builds_today}
              sub={`${overview.successful_builds_today} succeeded`} />
            <Stat icon={<GitCommit className="h-5 w-5 text-violet-500" />} label="Commits today"
              value={overview.commits_today}
              sub={`avg ${overview.avg_active_minutes}m active`} />
          </section>
        )}

        <section className="card">
          <div className="flex items-center justify-between border-b border-slate-200 px-5 py-3 dark:border-slate-800">
            <div className="flex items-center gap-2">
              <h2 className="text-sm font-semibold">Team — right now</h2>
              <span className="text-xs text-slate-500">(auto-refreshes via SignalR)</span>
            </div>
          </div>
          {devs.length === 0 ? (
            <div className="px-6 py-16 text-center text-sm text-slate-500">
              No developers yet. Install the Visual Studio extension and have your team sign in.
            </div>
          ) : (
            <div className="grid gap-3 p-4 sm:grid-cols-2 lg:grid-cols-3">
              {devs.map((d) => <DeveloperCard key={d.user_id} dev={d} />)}
            </div>
          )}
        </section>
      </main>
    </>
  );
}

function Stat({ icon, label, value, sub }: {
  icon: React.ReactNode; label: string; value: number; sub?: string;
}) {
  return (
    <div className="card p-5">
      <div className="flex items-center gap-2 text-sm font-medium text-slate-500">{icon}{label}</div>
      <div className="mt-2 flex items-end justify-between">
        <span className="text-3xl font-bold">{value}</span>
        {sub && <span className="text-xs text-slate-500">{sub}</span>}
      </div>
    </div>
  );
}

function DeveloperCard({ dev }: { dev: LiveDeveloper }) {
  return (
    <Link href={`/developers/${dev.user_id}`} className="card block p-4 transition-colors hover:border-brand-500/40">
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-full bg-brand-500/10 text-sm font-semibold text-brand-500">
            {initials(dev.full_name || dev.email)}
          </div>
          <div>
            <div className="font-medium">{dev.full_name || dev.email}</div>
            <div className="flex items-center gap-1.5 text-xs text-slate-500">
              <PresenceDot status={dev.status as Presence} />
              <span className="capitalize">{dev.status}</span>
              {dev.last_seen_at && <span>· seen {timeAgo(dev.last_seen_at)}</span>}
            </div>
          </div>
        </div>
      </div>

      <div className="mt-4 rounded-lg bg-slate-100 px-3 py-2 dark:bg-slate-800/50">
        <div className="text-xs uppercase tracking-wide text-slate-500">Current project</div>
        <div className="mt-1 truncate text-sm font-medium" title={dev.current_solution ?? ''}>
          {dev.current_project ?? <span className="text-slate-400">—</span>}
        </div>
      </div>

      <div className="mt-3 grid grid-cols-3 gap-2 text-xs">
        <Cell icon={<Clock className="h-3 w-3" />} label="Started" value={formatHM(dev.started_at)} />
        <Cell icon={<Zap className="h-3 w-3" />} label="Active" value={formatMinutes(dev.active_minutes_today)} />
        <Cell icon={<Activity className="h-3 w-3" />} label="Builds" value={String(dev.builds_today)} />
      </div>
    </Link>
  );
}

function Cell({ icon, label, value }: { icon: React.ReactNode; label: string; value: string }) {
  return (
    <div className="rounded-lg border border-slate-200 px-2 py-1.5 dark:border-slate-800">
      <div className="flex items-center gap-1 text-[10px] uppercase text-slate-500">{icon}{label}</div>
      <div className="text-sm font-semibold">{value}</div>
    </div>
  );
}

function initials(s: string): string {
  return s.split(/\s+/).filter(Boolean).slice(0, 2).map(w => w[0]?.toUpperCase()).join('') || '?';
}
