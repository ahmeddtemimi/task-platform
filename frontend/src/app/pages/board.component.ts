import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import {
  ApiError,
  Board,
  BoardColumn,
  Member,
  TaskComment,
  TaskItem,
  TaskPriority,
} from '../models';
import { ApiService } from '../services/api.service';

/**
 * Kanban board: columns with task cards, HTML5 drag-and-drop between
 * columns (with ◀ ▶ buttons as an accessible alternative), inline task
 * creation per column, and a detail panel with editing + comments.
 */
@Component({
  selector: 'app-board',
  standalone: true,
  imports: [FormsModule, RouterLink, DatePipe],
  template: `
    <section>
      <p><a routerLink="/projects">← All projects</a></p>

      @if (error()) {
        <p class="error">{{ error() }}</p>
      }

      @if (loading()) {
        <p class="muted">Loading board…</p>
      } @else if (board()) {
        <div class="header">
          <h1>{{ board()!.name }}</h1>
          <span class="muted">
            Members:
            @for (member of members(); track member.userId) {
              {{ member.name }} ({{ member.role }}){{ $last ? '' : ', ' }}
            }
          </span>
        </div>

        <form class="invite" (ngSubmit)="invite()">
          <input name="inviteEmail" type="email" [(ngModel)]="inviteEmail"
                 placeholder="Invite by email (must already have an account)" />
          <button type="submit">Add member</button>
        </form>

        <div class="board">
          @for (column of board()!.columns; track column.id) {
            <div class="column"
                 (dragover)="onDragOver($event)"
                 (drop)="onDrop($event, column)">
              <h2>{{ column.name }} <span class="count">{{ column.tasks.length }}</span></h2>

              @for (task of column.tasks; track task.id) {
                <article class="task" draggable="true"
                         (dragstart)="onDragStart(task)"
                         (click)="select(task)">
                  <p class="title">{{ task.title }}</p>
                  <p class="meta">
                    <span class="priority" [class]="'priority ' + task.priority.toLowerCase()">
                      {{ task.priority }}
                    </span>
                    @if (task.assigneeName) { <span>{{ task.assigneeName }}</span> }
                    @if (task.dueDate) { <span>Due {{ task.dueDate | date: 'MMM d' }}</span> }
                    @if (task.commentCount > 0) { <span>{{ task.commentCount }} comment(s)</span> }
                  </p>
                  <p class="moves">
                    <button type="button" title="Move left"
                            [disabled]="$first && column.position === 0"
                            (click)="moveBy(task, column, -1, $event)">◀</button>
                    <button type="button" title="Move right"
                            (click)="moveBy(task, column, 1, $event)">▶</button>
                  </p>
                </article>
              }

              @if (addingTo() === column.id) {
                <form class="add-form" (ngSubmit)="createTask(column)">
                  <input name="title" [(ngModel)]="newTaskTitle" required
                         placeholder="Task title" autofocus />
                  <select name="priority" [(ngModel)]="newTaskPriority">
                    <option>Low</option><option>Medium</option>
                    <option>High</option><option>Urgent</option>
                  </select>
                  <div class="row">
                    <button class="primary" type="submit">Add</button>
                    <button type="button" (click)="addingTo.set(null)">Cancel</button>
                  </div>
                </form>
              } @else {
                <button type="button" class="add" (click)="addingTo.set(column.id)">
                  + Add task
                </button>
              }
            </div>
          }
        </div>
      }

      @if (selected(); as task) {
        <aside class="panel">
          <div class="panel-header">
            <h2>Task details</h2>
            <button type="button" (click)="selected.set(null)">✕</button>
          </div>

          <form (ngSubmit)="saveTask(task)">
            <label for="t-title">Title</label>
            <input id="t-title" name="title" [(ngModel)]="editTitle" required />
            <label for="t-desc">Description</label>
            <textarea id="t-desc" name="description" [(ngModel)]="editDescription" rows="3"></textarea>
            <label for="t-priority">Priority</label>
            <select id="t-priority" name="priority" [(ngModel)]="editPriority">
              <option>Low</option><option>Medium</option>
              <option>High</option><option>Urgent</option>
            </select>
            <label for="t-assignee">Assignee</label>
            <select id="t-assignee" name="assignee" [(ngModel)]="editAssigneeId">
              <option [ngValue]="null">Unassigned</option>
              @for (member of members(); track member.userId) {
                <option [ngValue]="member.userId">{{ member.name }}</option>
              }
            </select>
            <label for="t-due">Due date</label>
            <input id="t-due" name="due" type="date" [(ngModel)]="editDueDate" />
            <div class="row actions">
              <button class="primary" type="submit">Save</button>
              <button type="button" class="danger" (click)="deleteTask(task)">Delete</button>
            </div>
          </form>

          <h3>Comments</h3>
          @for (comment of comments(); track comment.id) {
            <div class="comment">
              <p class="meta"><strong>{{ comment.authorName }}</strong>
                · {{ comment.createdAt | date: 'MMM d, HH:mm' }}</p>
              <p>{{ comment.body }}</p>
            </div>
          } @empty {
            <p class="muted">No comments yet.</p>
          }
          <form (ngSubmit)="addComment(task)">
            <textarea name="comment" [(ngModel)]="newComment" rows="2"
                      placeholder="Write a comment…" required></textarea>
            <button class="primary" type="submit">Comment</button>
          </form>
        </aside>
      }
    </section>
  `,
  styles: [`
    .header { display: flex; align-items: baseline; gap: 20px; flex-wrap: wrap; }
    h1 { font-size: 24px; margin: 4px 0 12px; }
    .invite { display: flex; gap: 8px; max-width: 520px; margin-bottom: 16px; }
    .board {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
      gap: 14px;
      align-items: start;
    }
    .column {
      background: #ebecf0;
      border-radius: var(--radius);
      padding: 10px;
      min-height: 160px;
    }
    .column h2 { font-size: 14px; text-transform: uppercase; letter-spacing: 0.04em; margin: 4px 2px 10px; }
    .count { color: var(--muted); font-weight: 400; }
    .task {
      background: var(--surface);
      border: 1px solid var(--border);
      border-radius: var(--radius);
      padding: 10px;
      margin-bottom: 8px;
      cursor: grab;
    }
    .task:hover { border-color: var(--accent); }
    .title { margin: 0 0 6px; font-weight: 600; }
    .meta { display: flex; gap: 10px; flex-wrap: wrap; font-size: 12px; color: var(--muted); margin: 0; }
    .priority { font-weight: 700; }
    .priority.low { color: #5e6c84; }
    .priority.medium { color: #0052cc; }
    .priority.high { color: #ff8b00; }
    .priority.urgent { color: var(--danger); }
    .moves { margin: 8px 0 0; display: flex; gap: 6px; }
    .moves button { padding: 2px 10px; font-size: 12px; }
    .add { width: 100%; background: transparent; border: none; text-align: left; color: var(--muted); }
    .add-form { display: flex; flex-direction: column; gap: 8px; }
    .row { display: flex; gap: 8px; }
    .panel {
      position: fixed; top: 0; right: 0; bottom: 0; width: min(400px, 92vw);
      background: var(--surface); border-left: 1px solid var(--border);
      box-shadow: -8px 0 24px rgba(9, 30, 66, 0.18);
      padding: 18px; overflow-y: auto; z-index: 10;
    }
    .panel-header { display: flex; justify-content: space-between; align-items: center; }
    .actions { margin-top: 16px; }
    .danger { color: var(--danger); border-color: #ffbdad; }
    .comment { border-top: 1px solid var(--border); padding: 8px 0; }
    .comment p { margin: 2px 0; }
    form button[type='submit'] { margin-top: 8px; }
  `],
})
export class BoardComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly route = inject(ActivatedRoute);

  protected readonly board = signal<Board | null>(null);
  protected readonly members = signal<Member[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly addingTo = signal<string | null>(null);
  protected readonly selected = signal<TaskItem | null>(null);
  protected readonly comments = signal<TaskComment[]>([]);

  protected inviteEmail = '';
  protected newTaskTitle = '';
  protected newTaskPriority: TaskPriority = 'Medium';
  protected newComment = '';

  protected editTitle = '';
  protected editDescription = '';
  protected editPriority: TaskPriority = 'Medium';
  protected editAssigneeId: string | null = null;
  protected editDueDate = '';

  private projectId = '';
  private boardId = '';
  private dragged: TaskItem | null = null;

  ngOnInit(): void {
    this.projectId = this.route.snapshot.paramMap.get('projectId') ?? '';
    this.boardId = this.route.snapshot.paramMap.get('boardId') ?? '';
    this.reload();
    this.api.listMembers(this.projectId).subscribe({
      next: (members) => this.members.set(members),
      error: (err: HttpErrorResponse) => this.fail(err),
    });
  }

  private reload(): void {
    this.api.getBoard(this.boardId).subscribe({
      next: (board) => {
        this.board.set(board);
        this.loading.set(false);
      },
      error: (err: HttpErrorResponse) => this.fail(err),
    });
  }

  invite(): void {
    const email = this.inviteEmail.trim();
    if (!email) return;
    this.api.addMember(this.projectId, email, 'Member').subscribe({
      next: (member) => {
        this.members.update((list) => [...list, member]);
        this.inviteEmail = '';
        this.error.set(null);
      },
      error: (err: HttpErrorResponse) => this.fail(err),
    });
  }

  createTask(column: BoardColumn): void {
    const title = this.newTaskTitle.trim();
    if (!title) return;
    this.api
      .createTask(column.id, { title, priority: this.newTaskPriority })
      .subscribe({
        next: () => {
          this.newTaskTitle = '';
          this.addingTo.set(null);
          this.reload();
        },
        error: (err: HttpErrorResponse) => this.fail(err),
      });
  }

  select(task: TaskItem): void {
    this.selected.set(task);
    this.editTitle = task.title;
    this.editDescription = task.description;
    this.editPriority = task.priority;
    this.editAssigneeId = task.assigneeId;
    this.editDueDate = task.dueDate ? task.dueDate.slice(0, 10) : '';
    this.api.listComments(task.id).subscribe({
      next: (comments) => this.comments.set(comments),
      error: (err: HttpErrorResponse) => this.fail(err),
    });
  }

  saveTask(task: TaskItem): void {
    this.api
      .updateTask(task.id, {
        title: this.editTitle.trim(),
        description: this.editDescription.trim(),
        priority: this.editPriority,
        assigneeId: this.editAssigneeId,
        dueDate: this.editDueDate ? new Date(this.editDueDate).toISOString() : null,
      })
      .subscribe({
        next: () => {
          this.selected.set(null);
          this.reload();
        },
        error: (err: HttpErrorResponse) => this.fail(err),
      });
  }

  deleteTask(task: TaskItem): void {
    this.api.deleteTask(task.id).subscribe({
      next: () => {
        this.selected.set(null);
        this.reload();
      },
      error: (err: HttpErrorResponse) => this.fail(err),
    });
  }

  addComment(task: TaskItem): void {
    const body = this.newComment.trim();
    if (!body) return;
    this.api.addComment(task.id, body).subscribe({
      next: (comment) => {
        this.comments.update((list) => [...list, comment]);
        this.newComment = '';
        this.reload();
      },
      error: (err: HttpErrorResponse) => this.fail(err),
    });
  }

  // Drag and drop (HTML5). Dropping appends to the end of the column;
  // the API re-numbers positions so ordering stays consistent.
  onDragStart(task: TaskItem): void {
    this.dragged = task;
  }

  onDragOver(event: DragEvent): void {
    event.preventDefault();
  }

  onDrop(event: DragEvent, column: BoardColumn): void {
    event.preventDefault();
    if (!this.dragged || this.dragged.columnId === column.id) return;
    this.api.moveTask(this.dragged.id, column.id, column.tasks.length).subscribe({
      next: () => this.reload(),
      error: (err: HttpErrorResponse) => this.fail(err),
    });
    this.dragged = null;
  }

  /** Accessible alternative to drag-and-drop: move one column left/right. */
  moveBy(task: TaskItem, column: BoardColumn, delta: number, event: Event): void {
    event.stopPropagation();
    const board = this.board();
    if (!board) return;
    const target = board.columns[column.position + delta];
    if (!target) return;
    this.api.moveTask(task.id, target.id, target.tasks.length).subscribe({
      next: () => this.reload(),
      error: (err: HttpErrorResponse) => this.fail(err),
    });
  }

  private fail(err: HttpErrorResponse): void {
    this.loading.set(false);
    const body = err.error as ApiError | undefined;
    this.error.set(body?.message ?? 'Could not reach the API. Is the backend running?');
  }
}
