'use client';

import { useEffect, useState } from 'react';
import { useParams } from 'next/navigation';
import Link from 'next/link';
import { Calendar, CheckCircle2, ChevronLeft, GitCommit, Hammer, Users } from 'lucide-react';
import Header from '@/components/Header';
import { api } from '@/lib/api';
import type { ProjectProgress } from '@/lib/types';
import { formatDate, formatMinutes, timeAgo } from '@/lib/format';

export default function ProjectDetailPage() {
  const params = useParams<{ id: string }>();
  const [data, setData] = useState<ProjectProgress | null>(null);

  useEffect(() => {
    let alive = true;
    async function load() {
      try {
        const d = await api.get<ProjectProgress>(`/api/dashboard/project/${params.id}`);
        if (alive) setData(d);
      } catch { /* ignore */ }
    }
    load();
    const t = setInterval(load, 30000);
    return () => { alive = false; clearInterval(t); };
  }, [params.id]);

  if (!data) {
    return (
      <>
        <Header title="Project" />
        <main className="p-6 text-sm text-slate-500">Loading...</main>
      </>
    );
  }

  return (
    <>
      <Header title={data.name} />
      <main className="flex-1 space-y-4 p-6">
        <Link href="/projects" className="inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-300">
          <ChevronLeft className="h-4 w-4" /> All projects
        </Link>

        <section className="grid gap-4 md:grid-cols-2 lg:grid-cols-4">
          <Stat icon={<Calendar className="h-5 w-5 text-brand-500" />} label="Started"
            value={formatDate(data.start_date)} sub={`${data.days_elapsed} days ago`} />
          <Stat icon={<Calendar className="h-5 w-5 text-amber-500" />} label="Planned end"
            value={data.planned_end_date ? formatDate(data.planned_end_date) : '—'}
            sub={data.days_remaining !== null ? `${data.days_remaining} days left` : 'no deadline set'} />
          <Stat icon={<Users className="h-5 w-5 text-emerald-500" />} label="Total active"
            value={`${data.total_active_hours}h`}
            sub={`${data.members.length} contributors`} />
          <Stat icon={<CheckCircle2 className="h-5 w-5 text-blue-500" />} label="Build success"
            value={`${data.success_rate_pct}%`}
            sub={`${data.builds_all_time} builds · ${data.commits_all_time} commits`} />
        </section>

        {data.progress_pct !== null && (
          <section className="card p-5">
            <div className="flex items-center justify-between text-sm">
              <span className="font-semibold">Calendar progress</span>
              <span className="text-slate-500">{data.progress_pct}%</span>
            </div>
            <div className="mt-2 h-3 w-full overflow-hidden rounded-full bg-slate-200 dark:bg-slate-800">
              <div className="h-full rounded-full bg-gradient-to-r from-brand-500 to-emerald-500 transition-all"
                style={{ width: `${data.progress_pct}%` }} />
            </div>
            <p className="mt-2 text-xs text-slate-500">
              Based on elapsed days against the planned deadline. Compare with actual contributor activity below to spot slippage.
            </p>
          </section>
        )}

        <section className="card">
          <div className="border-b border-slate-200 px-5 py-3 dark:border-slate-800">
            <h2 className="text-sm font-semibold">Members and contributions</h2>
          </div>
          {data.members.length === 0 ? (
            <div className="p-10 text-center text-sm text-slate-500">No members assigned yet.</div>
          ) : (
            <table className="w-full text-sm">
              <thead className="bg-slate-50 text-left text-xs uppercase text-slate-500 dark:bg-slate-800/50">
                <tr>
                  <th className="px-4 py-3">Developer</th>
                  <th className="px-4 py-3">Active time</th>
                  <th className="px-4 py-3">Commits</th>
                  <th className="px-4 py-3">Builds</th>
                  <th className="px-4 py-3">Last activity</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-200 dark:divide-slate-800">
                {data.members.map((m) => (
                  <tr key={m.user_id}>
                    <td className="px-4 py-3">
                      <Link href={`/developers/${m.user_id}`} className="font-medium hover:underline">{m.full_name}</Link>
                    </td>
                    <td className="px-4 py-3">{formatMinutes(m.active_minutes)}</td>
                    <td className="px-4 py-3"><GitCommit className="mr-1 inline h-3 w-3" />{m.commits}</td>
                    <td className="px-4 py-3"><Hammer className="mr-1 inline h-3 w-3" />{m.builds}</td>
                    <td className="px-4 py-3 text-xs text-slate-500">{timeAgo(m.last_worked_at)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </section>
      </main>
    </>
  );
}

function Stat({ icon, label, value, sub }: {
  icon: React.ReactNode; label: string; value: string; sub?: string;
}) {
  return (
    <div className="card p-5">
      <div className="flex items-center gap-2 text-sm font-medium text-slate-500">{icon}{label}</div>
      <div className="mt-2 text-xl font-bold">{value}</div>
      {sub && <div className="mt-1 text-xs text-slate-500">{sub}</div>}
    </div>
  );
}
