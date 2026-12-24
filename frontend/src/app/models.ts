/** Types mirroring the ASP.NET Core API DTOs (backend/Dtos/Dtos.cs). */

export interface User {
  id: string;
  name: string;
  email: string;
}

export interface AuthResponse {
  token: string;
  user: User;
}

export type ProjectRole = 'Owner' | 'Member';
export type TaskPriority = 'Low' | 'Medium' | 'High' | 'Urgent';

export interface Project {
  id: string;
  name: string;
  description: string;
  ownerId: string;
  myRole: ProjectRole;
  memberCount: number;
  boardCount: number;
  createdAt: string;
}

export interface Member {
  userId: string;
  name: string;
  email: string;
  role: ProjectRole;
  joinedAt: string;
}

export interface BoardSummary {
  id: string;
  projectId: string;
  name: string;
  createdAt: string;
}

export interface TaskItem {
  id: string;
  columnId: string;
  title: string;
  description: string;
  priority: TaskPriority;
  assigneeId: string | null;
  assigneeName: string | null;
  dueDate: string | null;
  position: number;
  commentCount: number;
  createdAt: string;
  updatedAt: string;
}

export interface BoardColumn {
  id: string;
  name: string;
  position: number;
  tasks: TaskItem[];
}

export interface Board {
  id: string;
  projectId: string;
  name: string;
  columns: BoardColumn[];
}

export interface TaskComment {
  id: string;
  taskId: string;
  authorId: string;
  authorName: string;
  body: string;
  createdAt: string;
}

export interface ApiError {
  code: string;
  message: string;
}
