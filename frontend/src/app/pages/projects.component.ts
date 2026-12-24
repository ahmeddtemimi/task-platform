import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiError, Project } from '../models';
import { ApiService } from '../services/api.service';

@Component({
  selector: 'app-projects',
  standalone: true,
  imports: [FormsModule],
  template: `
    <section class="layout">
      <div class="header">
        <h1>Your projects</h1>
        <button class="primary" type="button" (click)="showForm.set(!showForm())">
          {{ showForm() ? 'Cancel' : 'New project' }}
        </button>
      </div>

      @if (error()) {
        <p class="error">{{ error() }}</p>
      }

      @if (showForm()) {
        <form class="card form" (ngSubmit)="create()">
          <label for="name">Project name</label>
          <input id="name" name="name" [(ngModel)]="newName" required minlength="2" />
          <label for="description">Description</label>
          <textarea id="description" name="description" [(ngModel)]="newDescription" rows="2"></textarea>
          <button class="primary" type="submit" [disabled]="busy()">Create project</button>
        </form>
      }

      @if (loading()) {
        <p class="muted">Loading projects…</p>
      } @else if (projects().length === 0) {
        <p class="muted">No projects yet. Create your first one above.</p>
      } @else {
        <div class="grid">
          @for (project of projects(); track project.id) {
            <article class="card project" (click)="open(project)">
              <h2>{{ project.name }}</h2>
              <p class="muted">{{ project.description || 'No description.' }}</p>
              <p class="meta">
                <span class="badge">{{ project.myRole }}</span>
                {{ project.memberCount }} member(s) · {{ project.boardCount }} board(s)
              </p>
            </article>
          }
        </div>
      }
    </section>
  `,
  styles: [`
    .layout { max-width: 960px; margin: 0 auto; }
    .header { display: flex; align-items: center; justify-content: space-between; }
    h1 { font-size: 24px; }
    .card {
      background: var(--surface);
      border: 1px solid var(--border);
      border-radius: var(--radius);
      padding: 16px;
    }
    .form { margin-bottom: 20px; display: flex; flex-direction: column; }
    .form button { margin-top: 16px; align-self: flex-start; }
    .grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(260px, 1fr));
      gap: 16px;
    }
    .project { cursor: pointer; }
    .project:hover { border-color: var(--accent); }
    .project h2 { margin: 0 0 6px; font-size: 17px; }
    .meta { font-size: 13px; color: var(--muted); }
    .badge {
      background: #deebff; color: var(--accent-hover);
      border-radius: 999px; padding: 2px 8px; font-weight: 600; margin-right: 6px;
    }
  `],
})
export class ProjectsComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);

  protected readonly projects = signal<Project[]>([]);
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly showForm = signal(false);
  protected readonly error = signal<string | null>(null);

  protected newName = '';
  protected newDescription = '';

  ngOnInit(): void {
    this.api.listProjects().subscribe({
      next: (projects) => {
        this.projects.set(projects);
        this.loading.set(false);
      },
      error: (err: HttpErrorResponse) => this.fail(err),
    });
  }

  create(): void {
    this.busy.set(true);
    this.api.createProject(this.newName.trim(), this.newDescription.trim()).subscribe({
      next: (project) => {
        this.busy.set(false);
        this.showForm.set(false);
        this.newName = '';
        this.newDescription = '';
        this.projects.update((list) => [project, ...list]);
      },
      error: (err: HttpErrorResponse) => this.fail(err),
    });
  }

  /** Opens the project's first board (every project is created with one). */
  open(project: Project): void {
    this.api.listBoards(project.id).subscribe({
      next: (boards) => {
        if (boards.length > 0) {
          void this.router.navigate(['/projects', project.id, 'boards', boards[0].id]);
        } else {
          this.error.set('This project has no board yet.');
        }
      },
      error: (err: HttpErrorResponse) => this.fail(err),
    });
  }

  private fail(err: HttpErrorResponse): void {
    this.loading.set(false);
    this.busy.set(false);
    const body = err.error as ApiError | undefined;
    this.error.set(body?.message ?? 'Could not reach the API. Is the backend running?');
  }
}
