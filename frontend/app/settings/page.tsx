'use client';

import { useEffect, useState } from 'react';
import Header from '@/components/Header';
import { api } from '@/lib/api';
import type { User } from '@/lib/types';
import clsx from 'clsx';

export default function SettingsPage() {
  const [me, setMe] = useState<User | null>(null);
  const [users, setUsers] = useState<User[]>([]);

  async function load() {
    const [m, us] = await Promise.all([
      api.get<User>('/api/me'),
      api.get<User[]>('/api/users').catch(() => []),
    ]);
    setMe(m);
    setUsers(us || []);
  }

  useEffect(() => { load().catch(() => {}); }, []);

  async function toggleRole(u: User) {
    const next = u.role === 'admin' ? 'developer' : 'admin';
    if (!confirm(`Change ${u.full_name || u.email} to ${next}?`)) return;
    await api.patch(`/api/users/${u.id}/role`, { role: next });
    await load();
  }

  async function deactivate(u: User) {
    if (!confirm(`Deactivate ${u.full_name || u.email}? They won't be able to sign in.`)) return;
    await api.del(`/api/users/${u.id}`);
    await load();
  }

  return (
    <>
      <Header title="Settings" />
      <main className="flex-1 space-y-4 p-6">
        <section className="card max-w-2xl p-6">
          <h2 className="mb-4 text-sm font-semibold">Your account</h2>
          {me ? (
            <dl className="grid gap-3 text-sm">
              <Row label="Name" value={me.full_name || '—'} />
              <Row label="Email" value={me.email} />
              <Row label="Role" value={me.role.toUpperCase()} />
              <Row label="Created" value={new Date(me.created_at).toLocaleString()} />
            </dl>
          ) : <p className="text-sm text-slate-500">Loading...</p>}
        </section>

        {me?.role === 'admin' && (
          <section className="card overflow-hidden">
            <div className="border-b border-slate-200 px-5 py-3 dark:border-slate-800">
              <h2 className="text-sm font-semibold">Team members</h2>
            </div>
            <table className="w-full text-sm">
              <thead className="bg-slate-50 text-left text-xs uppercase text-slate-500 dark:bg-slate-800/50">
                <tr>
                  <th className="px-4 py-3">Name</th>
                  <th className="px-4 py-3">Email</th>
                  <th className="px-4 py-3">Role</th>
                  <th className="px-4 py-3"></th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-200 dark:divide-slate-800">
                {users.map((u) => (
                  <tr key={u.id}>
                    <td className="px-4 py-3 font-medium">{u.full_name || '—'}</td>
                    <td className="px-4 py-3">{u.email}</td>
                    <td className="px-4 py-3">
                      <span className={clsx('badge', u.role === 'admin' ? 'badge-info' : 'badge-offline')}>
                        {u.role.toUpperCase()}
                      </span>
                    </td>
                    <td className="px-4 py-3 text-right">
                      <button onClick={() => toggleRole(u)} className="btn-ghost text-xs">Toggle role</button>
                      {u.id !== me?.id && (
                        <button onClick={() => deactivate(u)} className="btn-ghost text-xs text-red-500">Deactivate</button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </section>
        )}

        <section className="card max-w-2xl p-6">
          <h2 className="mb-2 text-sm font-semibold">Visual Studio extension</h2>
          <p className="text-sm text-slate-500">
            Backend URL the extension should connect to:{' '}
            <code className="rounded bg-slate-100 px-1 dark:bg-slate-800">{process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5050'}</code>
          </p>
          <p className="mt-2 text-xs text-slate-500">
            Build the extension from <code>vsextension/</code> in your repo and have each developer install it.
          </p>
        </section>
      </main>
    </>
  );
}

function Row({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex justify-between border-b border-slate-200 py-2 dark:border-slate-800">
      <dt className="text-slate-500">{label}</dt>
      <dd className="font-medium">{value}</dd>
    </div>
  );
}
