import { format, formatDistanceToNow } from 'date-fns';

export function timeAgo(d: string | Date | undefined | null): string {
  if (!d) return '—';
  try { return formatDistanceToNow(new Date(d), { addSuffix: true }); } catch { return '—'; }
}

export function formatTime(d: string | Date | undefined | null): string {
  if (!d) return '—';
  try { return format(new Date(d), 'MMM d, HH:mm:ss'); } catch { return '—'; }
}

export function formatDate(d: string | Date | undefined | null): string {
  if (!d) return '—';
  try { return format(new Date(d), 'MMM d, yyyy'); } catch { return '—'; }
}

export function formatHM(d: string | Date | undefined | null): string {
  if (!d) return '—';
  try { return format(new Date(d), 'HH:mm'); } catch { return '—'; }
}

export function formatMinutes(minutes: number): string {
  if (!minutes) return '0m';
  const h = Math.floor(minutes / 60);
  const m = minutes % 60;
  if (h === 0) return `${m}m`;
  return `${h}h ${m}m`;
}

export function formatSeconds(sec: number): string {
  return formatMinutes(Math.floor((sec || 0) / 60));
}

export function activityLabel(kind: string): string {
  return {
    solution_opened: 'Opened solution',
    solution_closed: 'Closed solution',
    file_edited: 'Edited file',
    build_started: 'Started build',
    build_succeeded: 'Build succeeded',
    build_failed: 'Build failed',
    debug_started: 'Started debugging',
    debug_stopped: 'Stopped debugging',
    git_commit: 'Committed',
    git_branch_switched: 'Switched branch',
    idle_started: 'Went idle',
    idle_ended: 'Resumed activity',
    session_started: 'Started workday',
    session_ended: 'Ended workday',
    heartbeat: 'Active',
  }[kind] || kind.replace(/_/g, ' ');
}
