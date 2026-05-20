import clsx from 'clsx';
import type { Presence } from '@/lib/types';

export default function PresenceDot({ status, size = 'sm' }: { status: Presence; size?: 'sm' | 'md' }) {
  const cls = {
    online:  'bg-emerald-500',
    idle:    'bg-amber-500',
    offline: 'bg-slate-400',
  }[status];
  const sz = size === 'md' ? 'h-2.5 w-2.5' : 'h-1.5 w-1.5';
  return (
    <span className={clsx('relative inline-flex', sz)}>
      <span className={clsx('absolute inset-0 rounded-full opacity-60', cls, status === 'online' && 'animate-ping')} />
      <span className={clsx('relative rounded-full', cls, sz)} />
    </span>
  );
}
