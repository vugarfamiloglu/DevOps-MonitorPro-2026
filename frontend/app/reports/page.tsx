'use client';

import { useEffect, useMemo, useState } from 'react';
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import Header from '@/components/Header';
import { api } from '@/lib/api';
import type { DeveloperDetail, User } from '@/lib/types';
import { formatMinutes } from '@/lib/format';

type Row = { name: string; active: number; builds: number; commits: number };

export default function ReportsPage() {
  const [users, setUsers] = useState<User[]>([]);
  const [rows, setRows] = useState<Row[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let alive = true;
    async function load() {
      try {
        const us = await api.get<User[]>('/api/users');
        if (!alive) return;
        const devs = us.filter(u => u.role === 'developer');
        setUsers(devs);

        const details = await Promise.all(devs.map(d =>
          api.get<DeveloperDetail>(`/api/dashboard/developer/${d.id}`).catch(() => null)));
        if (!alive) return;
        const r: Row[] = details.filter(Boolean).map(d => {
          const total = (d as DeveloperDetail).last_seven_days.reduce(
            (acc, x) => ({
              active: acc.active + x.active_minutes,
              builds: acc.builds + x.builds,
              commits: acc.commits + x.commits,
            }), { active: 0, builds: 0, commits: 0 });
          return {
            name: (d as DeveloperDetail).full_name || (d as DeveloperDetail).email,
            ...total,
          };
        });
        setRows(r);
      } finally {
        if (alive) setLoading(false);
      }
    }
    load();
    return () => { alive = false; };
  }, []);

  const totalActive  = useMemo(() => rows.reduce((s, r) => s + r.active, 0), [rows]);
  const totalBuilds  = useMemo(() => rows.reduce((s, r) => s + r.builds, 0), [rows]);
  const totalCommits = useMemo(() => rows.reduce((s, r) => s + r.commits, 0), [rows]);

  return (
    <>
      <Header title="7-day team report" />
      <main className="flex-1 space-y-4 p-6">
        <section className="grid gap-4 md:grid-cols-3">
          <Card label="Total active time" value={formatMinutes(totalActive)} />
          <Card label="Builds" value={String(totalBuilds)} />
          <Card label="Commits" value={String(totalCommits)} />
        </section>

        <section className="card p-5">
          <h2 className="mb-3 text-sm font-semibold">Active minutes by developer (last 7 days)</h2>
          {loading ? (
            <div className="h-64 flex items-center justify-center text-sm text-slate-500">Loading...</div>
          ) : rows.length === 0 ? (
            <div className="h-64 flex items-center justify-center text-sm text-slate-500">
              No developer data yet.
            </div>
          ) : (
            <ResponsiveContainer width="100%" height={300}>
              <BarChart data={rows} layout="vertical" margin={{ left: 24 }}>
                <CartesianGrid strokeDasharray="3 3" stroke="#374151" opacity={0.2} />
                <XAxis type="number" tick={{ fontSize: 11, fill: '#94a3b8' }} unit="m" />
                <YAxis type="category" dataKey="name" tick={{ fontSize: 11, fill: '#94a3b8' }} width={120} />
                <Tooltip contentStyle={{ background: '#0f172a', border: '1px solid #1e293b', borderRadius: 8, fontSize: 12 }} />
                <Bar dataKey="active" fill="#6366f1" radius={[0, 4, 4, 0]} />
              </BarChart>
            </ResponsiveContainer>
          )}
        </section>

        <section className="card overflow-hidden">
          <div className="border-b border-slate-200 px-5 py-3 dark:border-slate-800">
            <h2 className="text-sm font-semibold">Per-developer totals</h2>
          </div>
          <table className="w-full text-sm">
            <thead className="bg-slate-50 text-left text-xs uppercase text-slate-500 dark:bg-slate-800/50">
              <tr>
                <th className="px-4 py-3">Developer</th>
                <th className="px-4 py-3">Active</th>
                <th className="px-4 py-3">Builds</th>
                <th className="px-4 py-3">Commits</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-200 dark:divide-slate-800">
              {rows.map((r, i) => (
                <tr key={i}>
                  <td className="px-4 py-3 font-medium">{r.name}</td>
                  <td className="px-4 py-3">{formatMinutes(r.active)}</td>
                  <td className="px-4 py-3">{r.builds}</td>
                  <td className="px-4 py-3">{r.commits}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </section>
      </main>
    </>
  );
}

function Card({ label, value }: { label: string; value: string }) {
  return (
    <div className="card p-5">
      <div className="text-xs uppercase text-slate-500">{label}</div>
      <div className="mt-2 text-3xl font-bold">{value}</div>
    </div>
  );
}
