'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import { Plus } from 'lucide-react';
import Header from '@/components/Header';
import { api } from '@/lib/api';
import type { Project, ProjectStatus, User } from '@/lib/types';
import { formatDate } from '@/lib/format';
import clsx from 'clsx';

const STATUSES: { value: ProjectStatus; label: string }[] = [
  { value: 'planning',    label: 'Planning' },
  { value: 'in_progress', label: 'In progress' },
  { value: 'on_hold',     label: 'On hold' },
  { value: 'completed',   label: 'Completed' },
  { value: 'cancelled',   label: 'Cancelled' },
];

export default function ProjectsPage() {
  const [projects, setProjects] = useState<Project[]>([]);
  const [users, setUsers] = useState<User[]>([]);
  const [creating, setCreating] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // form state
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [repo, setRepo] = useState('');
  const [startDate, setStartDate] = useState(new Date().toISOString().slice(0, 10));
  const [endDate, setEndDate] = useState('');
  const [status, setStatus] = useState<ProjectStatus>('in_progress');
  const [memberIds, setMemberIds] = useState<string[]>([]);

  async function load() {
    const [p, u] = await Promise.all([
      api.get<Project[]>('/api/projects'),
      api.get<User[]>('/api/users'),
    ]);
    setProjects(p || []);
    setUsers(u || []);
  }

  useEffect(() => { load().catch(() => {}); }, []);

  async function create(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    try {
      await api.post('/api/projects', {
        name, description,
        repository_url: repo || null,
        start_date: new Date(startDate).toISOString(),
        planned_end_date: endDate ? new Date(endDate).toISOString() : null,
        status,
        member_ids: memberIds,
      });
      setCreating(false);
      setName(''); setDescription(''); setRepo(''); setEndDate(''); setMemberIds([]);
      await load();
    } catch (err: any) {
      setError(err.message);
    }
  }

  return (
    <>
      <Header title="Projects" />
      <main className="flex-1 space-y-4 p-6">
        <div className="flex justify-end">
          <button onClick={() => setCreating(!creating)} className="btn-primary">
            <Plus className="h-4 w-4" /> New project
          </button>
        </div>

        {creating && (
          <form onSubmit={create} className="card space-y-4 p-5">
            {error && <div className="rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700 dark:border-red-900 dark:bg-red-950 dark:text-red-200">{error}</div>}
            <div className="grid gap-4 md:grid-cols-2">
              <div>
                <label className="label">Name</label>
                <input className="input" required value={name} onChange={(e) => setName(e.target.value)} placeholder="Payment Gateway" />
              </div>
              <div>
                <label className="label">Repository URL</label>
                <input className="input" value={repo} onChange={(e) => setRepo(e.target.value)} placeholder="https://github.com/acme/payments" />
              </div>
              <div>
                <label className="label">Start date</label>
                <input type="date" required className="input" value={startDate} onChange={(e) => setStartDate(e.target.value)} />
              </div>
              <div>
                <label className="label">Planned end date</label>
                <input type="date" className="input" value={endDate} onChange={(e) => setEndDate(e.target.value)} />
              </div>
              <div>
                <label className="label">Status</label>
                <select className="input" value={status} onChange={(e) => setStatus(e.target.value as ProjectStatus)}>
                  {STATUSES.map((s) => <option key={s.value} value={s.value}>{s.label}</option>)}
                </select>
              </div>
            </div>
            <div>
              <label className="label">Description</label>
              <textarea className="input" rows={2} value={description} onChange={(e) => setDescription(e.target.value)} />
            </div>
            <div>
              <label className="label">Assigned developers</label>
              <div className="flex flex-wrap gap-2">
                {users.filter(u => u.role === 'developer').map((u) => {
                  const selected = memberIds.includes(u.id);
                  return (
                    <button type="button" key={u.id}
                      onClick={() => setMemberIds(p => selected ? p.filter(x => x !== u.id) : [...p, u.id])}
                      className={clsx(
                        'rounded-full border px-3 py-1 text-xs transition-colors',
                        selected
                          ? 'border-brand-500 bg-brand-500 text-white'
                          : 'border-slate-300 hover:bg-slate-100 dark:border-slate-700 dark:hover:bg-slate-800'
                      )}>
                      {u.full_name || u.email}
                    </button>
                  );
                })}
              </div>
            </div>
            <div className="flex justify-end gap-2 border-t border-slate-200 pt-3 dark:border-slate-800">
              <button type="button" onClick={() => setCreating(false)} className="btn-secondary">Cancel</button>
              <button type="submit" className="btn-primary">Create</button>
            </div>
          </form>
        )}

        <div className="card overflow-hidden">
          {projects.length === 0 ? (
            <div className="p-10 text-center text-sm text-slate-500">
              No projects yet. Click <strong>New project</strong> to add one.
            </div>
          ) : (
            <table className="w-full text-sm">
              <thead className="bg-slate-50 text-left text-xs uppercase text-slate-500 dark:bg-slate-800/50">
                <tr>
                  <th className="px-4 py-3">Name</th>
                  <th className="px-4 py-3">Status</th>
                  <th className="px-4 py-3">Start</th>
                  <th className="px-4 py-3">Planned end</th>
                  <th className="px-4 py-3">Members</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-200 dark:divide-slate-800">
                {projects.map((p) => (
                  <tr key={p.id} className="hover:bg-slate-50 dark:hover:bg-slate-800/30">
                    <td className="px-4 py-3">
                      <Link href={`/projects/${p.id}`} className="font-medium hover:underline">{p.name}</Link>
                      {p.description && <div className="text-xs text-slate-500 truncate max-w-md">{p.description}</div>}
                    </td>
                    <td className="px-4 py-3"><StatusBadge status={p.status} /></td>
                    <td className="px-4 py-3 text-xs text-slate-500">{formatDate(p.start_date)}</td>
                    <td className="px-4 py-3 text-xs text-slate-500">{formatDate(p.planned_end_date)}</td>
                    <td className="px-4 py-3 text-xs text-slate-500">{p.members.length}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </div>
      </main>
    </>
  );
}

function StatusBadge({ status }: { status: ProjectStatus }) {
  const cls = {
    planning:    'bg-slate-200 text-slate-700 dark:bg-slate-800 dark:text-slate-300',
    in_progress: 'bg-emerald-100 text-emerald-700 dark:bg-emerald-950 dark:text-emerald-300',
    on_hold:     'bg-amber-100 text-amber-700 dark:bg-amber-950 dark:text-amber-300',
    completed:   'bg-blue-100 text-blue-700 dark:bg-blue-950 dark:text-blue-300',
    cancelled:   'bg-red-100 text-red-700 dark:bg-red-950 dark:text-red-300',
  }[status];
  return <span className={clsx('inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium', cls)}>
    {status.replace('_', ' ').toUpperCase()}
  </span>;
}
