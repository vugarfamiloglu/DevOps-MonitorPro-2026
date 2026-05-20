export type Role = 'admin' | 'developer';

export type User = {
  id: string;
  email: string;
  full_name: string;
  role: Role;
  is_active: boolean;
  created_at: string;
  last_seen_at: string | null;
};

export type Presence = 'online' | 'idle' | 'offline';

export type LiveDeveloper = {
  user_id: string;
  full_name: string;
  email: string;
  status: Presence;
  current_project: string | null;
  current_solution: string | null;
  started_at: string | null;
  last_seen_at: string | null;
  active_minutes_today: number;
  builds_today: number;
  commits_today: number;
};

export type TodayOverview = {
  total_developers: number;
  online_now: number;
  idle_now: number;
  offline_now: number;
  open_projects: number;
  builds_today: number;
  successful_builds_today: number;
  commits_today: number;
  avg_active_minutes: number;
};

export type DayBucket = {
  date: string;
  active_minutes: number;
  builds: number;
  commits: number;
};

export type ProjectTimeBucket = {
  project_id: string | null;
  project_name: string;
  active_seconds: number;
};

export type RecentActivity = {
  kind: string;
  solution_name: string | null;
  project_name: string | null;
  target: string | null;
  occurred_at: string;
};

export type DeveloperDetail = {
  user_id: string;
  full_name: string;
  email: string;
  status: Presence;
  today_start: string | null;
  today_end: string | null;
  active_minutes_today: number;
  idle_minutes_today: number;
  builds_today: number;
  failed_builds_today: number;
  commits_today: number;
  today: ProjectTimeBucket[];
  last_seven_days: DayBucket[];
  recent_activities: RecentActivity[];
};

export type ProjectStatus = 'planning' | 'in_progress' | 'on_hold' | 'completed' | 'cancelled';

export type Project = {
  id: string;
  name: string;
  description: string;
  repository_url: string | null;
  start_date: string;
  planned_end_date: string | null;
  actual_end_date: string | null;
  status: ProjectStatus;
  created_at: string;
  updated_at: string;
  members: User[];
};

export type MemberContrib = {
  user_id: string;
  full_name: string;
  active_minutes: number;
  commits: number;
  builds: number;
  last_worked_at: string | null;
};

export type ProjectProgress = {
  id: string;
  name: string;
  status: ProjectStatus;
  start_date: string;
  planned_end_date: string | null;
  actual_end_date: string | null;
  days_elapsed: number;
  days_remaining: number | null;
  progress_pct: number | null;
  total_active_hours: number;
  commits_all_time: number;
  builds_all_time: number;
  success_rate_pct: number;
  members: MemberContrib[];
};
