'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import Header from '@/components/Header';
import PresenceDot from '@/components/PresenceDot';
import { api } from '@/lib/api';
import type { LiveDeveloper, Presence } from '@/lib/types';
import { formatHM, formatMinutes, timeAgo } from '@/lib/format';

export default function DevelopersPage() {
  const [devs, setDevs] = useState<LiveDeveloper[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let alive = true;
    async function load() {
      try {
        const d = await api.get<LiveDeveloper[]>('/api/dashboard/live');
        if (alive) setDevs(d || []);
      } finally {
        if (alive) setLoading(false);
      }
    }
    load();
    const t = setInterval(load, 15000);
    return () => { alive = false; clearInterval(t); };
  }, []);

  return (
    <>
      <Header title="Developers" />
      <main className="flex-1 space-y-4 p-6">
        <div className="card overflow-hidden">
          {loading && devs.length === 0 ? (
            <div className="p-6 text-center text-sm text-slate-500">Loading...</div>
          ) : (
            <table className="w-full text-sm">
              <thead className="bg-slate-50 text-left text-xs uppercase text-slate-500 dark:bg-slate-800/50">
                <tr>
                  <th className="px-4 py-3">Developer</th>
                  <th className="px-4 py-3">Status</th>
                  <th className="px-4 py-3">Current project</th>
                  <th className="px-4 py-3">Day started</th>
                  <th className="px-4 py-3">Active</th>
                  <th className="px-4 py-3">Builds</th>
                  <th className="px-4 py-3">Commits</th>
                  <th className="px-4 py-3">Last seen</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-200 dark:divide-slate-800">
                {devs.map((d) => (
                  <tr key={d.user_id} className="hover:bg-slate-50 dark:hover:bg-slate-800/30">
                    <td className="px-4 py-3">
                      <Link href={`/developers/${d.user_id}`} className="font-medium hover:underline">
                        {d.full_name || d.email}
                      </Link>
                      <div className="text-xs text-slate-500">{d.email}</div>
                    </td>
                    <td className="px-4 py-3">
                      <span className="inline-flex items-center gap-1.5">
                        <PresenceDot status={d.status as Presence} />
                        <span className="capitalize">{d.status}</span>
                      </span>
                    </td>
                    <td className="px-4 py-3">
                      {d.current_project ?? <span className="text-slate-500">—</span>}
                    </td>
                    <td className="px-4 py-3 text-xs text-slate-500">{formatHM(d.started_at)}</td>
                    <td className="px-4 py-3 text-xs">{formatMinutes(d.active_minutes_today)}</td>
                    <td className="px-4 py-3 text-xs">{d.builds_today}</td>
                    <td className="px-4 py-3 text-xs">{d.commits_today}</td>
                    <td className="px-4 py-3 text-xs text-slate-500">{timeAgo(d.last_seen_at)}</td>
                  </tr>
                ))}
                {devs.length === 0 && (
                  <tr><td colSpan={8} className="px-6 py-10 text-center text-sm text-slate-500">
                    No developers yet.
                  </td></tr>
                )}
              </tbody>
            </table>
          )}
        </div>
      </main>
    </>
  );
}
