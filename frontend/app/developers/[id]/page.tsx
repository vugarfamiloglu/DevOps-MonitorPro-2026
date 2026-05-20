'use client';

import { useEffect, useState } from 'react';
import { useParams } from 'next/navigation';
import Link from 'next/link';
import { ChevronLeft, Clock, Coffee, GitCommit, Hammer, Pause, XCircle } from 'lucide-react';
import { Bar, BarChart, CartesianGrid, Cell, Pie, PieChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import Header from '@/components/Header';
import PresenceDot from '@/components/PresenceDot';
import { api } from '@/lib/api';
import type { DeveloperDetail } from '@/lib/types';
import { activityLabel, formatHM, formatMinutes, formatTime, timeAgo } from '@/lib/format';

const COLORS = ['#6366f1', '#10b981', '#f59e0b', '#06b6d4', '#ec4899', '#8b5cf6', '#ef4444', '#14b8a6'];

export default function DeveloperDetailPage() {
  const params = useParams<{ id: string }>();
  const [data, setData] = useState<DeveloperDetail | null>(null);

  useEffect(() => {
    let alive = true;
    async function load() {
      try {
        const d = await api.get<DeveloperDetail>(`/api/dashboard/developer/${params.id}`);
        if (alive) setData(d);
      } catch { /* ignore */ }
    }
    load();
    const t = setInterval(load, 20000);
    return () => { alive = false; clearInterval(t); };
  }, [params.id]);

  if (!data) {
    return (
      <>
        <Header title="Developer" />
        <main className="p-6 text-sm text-slate-500">Loading...</main>
      </>
    );
  }

  const pieData = data.today.map((b, i) => ({
    name: b.project_name,
    value: Math.max(1, Math.floor(b.active_seconds / 60)),
    color: COLORS[i % COLORS.length],
  }));

  return (
    <>
      <Header title={data.full_name || data.email} />
      <main className="flex-1 space-y-4 p-6">
        <Link href="/developers" className="inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-300">
          <ChevronLeft className="h-4 w-4" /> All developers
        </Link>

        <section className="grid gap-4 md:grid-cols-2 lg:grid-cols-4">
          <Stat icon={<PresenceDot status={data.status as any} size="md" />} label="Status" value={data.status} capitalize />
          <Stat icon={<Clock className="h-5 w-5 text-brand-500" />} label="Today started"
            value={formatHM(data.today_start)} sub={data.today_end ? `ended ${formatHM(data.today_end)}` : 'ongoing'} />
          <Stat icon={<Hammer className="h-5 w-5 text-blue-500" />} label="Active today"
            value={formatMinutes(data.active_minutes_today)}
            sub={data.idle_minutes_today ? `${formatMinutes(data.idle_minutes_today)} idle` : ''} />
          <Stat icon={<GitCommit className="h-5 w-5 text-violet-500" />} label="Today"
            value={`${data.builds_today} builds`}
            sub={`${data.commits_today} commits${data.failed_builds_today ? ` · ${data.failed_builds_today} failed` : ''}`} />
        </section>

        <section className="grid gap-4 lg:grid-cols-3">
          <div className="card p-5 lg:col-span-2">
            <h2 className="mb-3 text-sm font-semibold">Last 7 days — active time</h2>
            <ResponsiveContainer width="100%" height={220}>
              <BarChart data={data.last_seven_days}>
                <CartesianGrid strokeDasharray="3 3" stroke="#374151" opacity={0.2} />
                <XAxis dataKey="date" tick={{ fontSize: 11, fill: '#94a3b8' }}
                  tickFormatter={(v) => v.slice(5)} />
                <YAxis tick={{ fontSize: 11, fill: '#94a3b8' }} unit="m" />
                <Tooltip contentStyle={{ background: '#0f172a', border: '1px solid #1e293b', borderRadius: 8, fontSize: 12 }}
                  labelStyle={{ color: '#e2e8f0' }} />
                <Bar dataKey="active_minutes" fill="#6366f1" radius={[4, 4, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </div>

          <div className="card p-5">
            <h2 className="mb-3 text-sm font-semibold">Today by project</h2>
            {pieData.length === 0 ? (
              <div className="flex h-44 items-center justify-center text-sm text-slate-500">No project time today</div>
            ) : (
              <ResponsiveContainer width="100%" height={220}>
                <PieChart>
                  <Pie data={pieData} dataKey="value" nameKey="name" innerRadius={45} outerRadius={75} paddingAngle={2}>
                    {pieData.map((entry, i) => <Cell key={i} fill={entry.color} />)}
                  </Pie>
                  <Tooltip contentStyle={{ background: '#0f172a', border: '1px solid #1e293b', borderRadius: 8, fontSize: 12 }}
                    formatter={(v: any) => [`${v} min`, '']} />
                </PieChart>
              </ResponsiveContainer>
            )}
            <ul className="mt-2 space-y-1 text-xs">
              {data.today.slice(0, 6).map((b, i) => (
                <li key={i} className="flex items-center justify-between">
                  <span className="flex items-center gap-2">
                    <span className="h-2 w-2 rounded-full" style={{ background: COLORS[i % COLORS.length] }} />
                    {b.project_name}
                  </span>
                  <span className="text-slate-500">{formatMinutes(Math.floor(b.active_seconds / 60))}</span>
                </li>
              ))}
            </ul>
          </div>
        </section>

        <section className="card">
          <div className="border-b border-slate-200 px-5 py-3 dark:border-slate-800">
            <h2 className="text-sm font-semibold">Recent activity</h2>
          </div>
          <ul className="divide-y divide-slate-200 dark:divide-slate-800">
            {data.recent_activities.length === 0 && (
              <li className="px-5 py-10 text-center text-sm text-slate-500">No activity yet today.</li>
            )}
            {data.recent_activities.map((a, i) => (
              <li key={i} className="flex items-center justify-between px-5 py-3 text-sm">
                <div className="flex items-center gap-3">
                  <ActivityIcon kind={a.kind} />
                  <div>
                    <div className="font-medium">{activityLabel(a.kind)}</div>
                    <div className="text-xs text-slate-500">
                      {a.project_name && <span>{a.project_name}</span>}
                      {a.target && <span> · {a.target}</span>}
                      {!a.project_name && a.solution_name && <span>{a.solution_name}</span>}
                    </div>
                  </div>
                </div>
                <div className="text-xs text-slate-500" title={formatTime(a.occurred_at)}>{timeAgo(a.occurred_at)}</div>
              </li>
            ))}
          </ul>
        </section>
      </main>
    </>
  );
}

function Stat({ icon, label, value, sub, capitalize }: {
  icon: React.ReactNode; label: string; value: string; sub?: string; capitalize?: boolean;
}) {
  return (
    <div className="card p-5">
      <div className="flex items-center gap-2 text-sm font-medium text-slate-500">{icon}{label}</div>
      <div className={`mt-2 text-2xl font-bold ${capitalize ? 'capitalize' : ''}`}>{value}</div>
      {sub && <div className="mt-1 text-xs text-slate-500">{sub}</div>}
    </div>
  );
}

function ActivityIcon({ kind }: { kind: string }) {
  const cls = 'h-4 w-4';
  if (kind === 'build_succeeded') return <Hammer className={`${cls} text-emerald-500`} />;
  if (kind === 'build_failed') return <XCircle className={`${cls} text-red-500`} />;
  if (kind === 'git_commit') return <GitCommit className={`${cls} text-violet-500`} />;
  if (kind === 'idle_started') return <Coffee className={`${cls} text-amber-500`} />;
  if (kind === 'idle_ended') return <Pause className={`${cls} text-slate-500`} />;
  return <Clock className={`${cls} text-slate-500`} />;
}
