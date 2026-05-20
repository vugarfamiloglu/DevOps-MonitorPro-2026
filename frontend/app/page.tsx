'use client';

import Link from 'next/link';
import { useEffect } from 'react';
import { useRouter } from 'next/navigation';
import { Activity, BarChart3, Clock, Code2, GitCommit, ShieldCheck, Users } from 'lucide-react';
import { getToken } from '@/lib/auth';

export default function Landing() {
  const router = useRouter();
  useEffect(() => { if (getToken()) router.replace('/dashboard'); }, [router]);

  return (
    <main className="min-h-screen bg-gradient-to-b from-slate-950 via-slate-900 to-slate-950 text-slate-100">
      <header className="container mx-auto flex items-center justify-between px-6 py-6">
        <div className="flex items-center gap-2 text-xl font-bold">
          <Code2 className="h-6 w-6 text-brand-400" />
          DevOps Monitor Pro
        </div>
        <nav className="flex items-center gap-3">
          <Link href="/login" className="btn-ghost text-slate-200 hover:text-white">Sign in</Link>
          <Link href="/register" className="btn-primary">Get started</Link>
        </nav>
      </header>

      <section className="container mx-auto px-6 pb-16 pt-12 text-center">
        <h1 className="mx-auto max-w-3xl text-4xl font-extrabold tracking-tight md:text-6xl">
          See what your dev team is{' '}
          <span className="bg-gradient-to-r from-brand-400 to-cyan-300 bg-clip-text text-transparent">
            actually building
          </span>
        </h1>
        <p className="mx-auto mt-6 max-w-2xl text-lg text-slate-300">
          A lightweight Visual Studio extension streams real work signals — projects, builds,
          commits, focus time — to a live team dashboard. No timesheets, no spyware, no surprises.
        </p>
        <div className="mt-8 flex items-center justify-center gap-3">
          <Link href="/register" className="btn-primary text-base">Get started — free</Link>
          <a href="#how" className="btn-secondary text-base">How it works</a>
        </div>
      </section>

      <section id="how" className="container mx-auto grid gap-6 px-6 pb-20 md:grid-cols-3">
        <Feature icon={<Users className="h-6 w-6" />} title="Live team grid"
          desc="One screen shows who's online, what project they're on, and how long they've been at it today." />
        <Feature icon={<Activity className="h-6 w-6" />} title="Activity timeline"
          desc="Per-developer feed of builds, debugs, commits, branch switches — sourced from Visual Studio itself." />
        <Feature icon={<Clock className="h-6 w-6" />} title="Day boundaries"
          desc="Captures when each developer started and ended their workday — no manual punch-ins." />
        <Feature icon={<BarChart3 className="h-6 w-6" />} title="Project burn-down"
          desc="Track time spent per project, compare it to the planned deadline, and forecast slippage early." />
        <Feature icon={<GitCommit className="h-6 w-6" />} title="Build & commit metrics"
          desc="Aggregate success rate, average build duration, commit frequency per developer and per project." />
        <Feature icon={<ShieldCheck className="h-6 w-6" />} title="Privacy first"
          desc="Metadata only — never source code, never keystrokes, never screenshots. Developer can pause anytime." />
      </section>

      <footer className="border-t border-slate-800 py-8 text-center text-sm text-slate-500">
        DevOps Monitor Pro · MIT license · ASP.NET Core + Next.js + Visual Studio Extension
      </footer>
    </main>
  );
}

function Feature({ icon, title, desc }: { icon: React.ReactNode; title: string; desc: string }) {
  return (
    <div className="rounded-2xl border border-slate-800 bg-slate-900/50 p-6 backdrop-blur">
      <div className="mb-3 inline-flex h-10 w-10 items-center justify-center rounded-lg bg-brand-500/10 text-brand-400">
        {icon}
      </div>
      <h3 className="text-lg font-semibold text-white">{title}</h3>
      <p className="mt-2 text-sm text-slate-400">{desc}</p>
    </div>
  );
}
