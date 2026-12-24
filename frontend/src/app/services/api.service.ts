import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import {
  Board,
  BoardSummary,
  Member,
  Project,
  ProjectRole,
  TaskComment,
  TaskItem,
  TaskPriority,
} from '../models';

export interface CreateTaskPayload {
  title: string;
  description?: string;
  priority: TaskPriority;
  assigneeId?: string | null;
  dueDate?: string | null;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiUrl;

  // Projects & members
  listProjects(): Observable<Project[]> {
    return this.http.get<Project[]>(`${this.base}/projects`);
  }

  createProject(name: string, description: string): Observable<Project> {
    return this.http.post<Project>(`${this.base}/projects`, { name, description });
  }

  listMembers(projectId: string): Observable<Member[]> {
    return this.http.get<Member[]>(`${this.base}/projects/${projectId}/members`);
  }

  addMember(projectId: string, email: string, role: ProjectRole): Observable<Member> {
    return this.http.post<Member>(`${this.base}/projects/${projectId}/members`, { email, role });
  }

  // Boards
  listBoards(projectId: string): Observable<BoardSummary[]> {
    return this.http.get<BoardSummary[]>(`${this.base}/projects/${projectId}/boards`);
  }

  getBoard(boardId: string): Observable<Board> {
    return this.http.get<Board>(`${this.base}/boards/${boardId}`);
  }

  // Tasks & comments
  createTask(columnId: string, payload: CreateTaskPayload): Observable<TaskItem> {
    return this.http.post<TaskItem>(`${this.base}/columns/${columnId}/tasks`, payload);
  }

  updateTask(taskId: string, payload: CreateTaskPayload): Observable<TaskItem> {
    return this.http.put<TaskItem>(`${this.base}/tasks/${taskId}`, payload);
  }

  moveTask(taskId: string, columnId: string, position: number): Observable<TaskItem> {
    return this.http.post<TaskItem>(`${this.base}/tasks/${taskId}/move`, { columnId, position });
  }

  deleteTask(taskId: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/tasks/${taskId}`);
  }

  listComments(taskId: string): Observable<TaskComment[]> {
    return this.http.get<TaskComment[]>(`${this.base}/tasks/${taskId}/comments`);
  }

  addComment(taskId: string, body: string): Observable<TaskComment> {
    return this.http.post<TaskComment>(`${this.base}/tasks/${taskId}/comments`, { body });
  }
}
