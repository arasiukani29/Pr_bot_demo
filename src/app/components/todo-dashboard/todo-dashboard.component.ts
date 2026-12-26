import { Component, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { EMPTY, of, Subject, timer } from 'rxjs';
import { catchError, switchMap, takeUntil } from 'rxjs/operators';
import { TodoDashboardService, TodoItemDto, TodoSummary } from '../../services/todo-dashboard.service';

@Component({
  selector: 'app-todo-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './todo-dashboard.component.html'
})
export class TodoDashboardComponent implements OnInit, OnDestroy {
  private readonly basePollDelayMs = 5000;
  private readonly maxPollDelayMs = 60000;

  summary: TodoSummary | null = null;
  items: TodoItemDto[] = [];
  searchQuery = '';
  summaryErrorMessage = '';
  searchErrorMessage = '';

  private destroy$ = new Subject<void>();
  private search$ = new Subject<string>();
  private pollFailureCount = 0;

  constructor(public dashboardService: TodoDashboardService) {}

  get errorMessage(): string {
    return [this.summaryErrorMessage, this.searchErrorMessage].filter(Boolean).join(' ');
  }

  ngOnInit(): void {
    this.pollSummary(0);

    this.search$
      .pipe(
        takeUntil(this.destroy$),
        switchMap((query) => {
          if (!query) {
            return of([] as TodoItemDto[]);
          }
          return this.dashboardService.searchTodos(query).pipe(
            catchError(() => {
              this.searchErrorMessage = 'Failed to search todos. Please try again.';
              return of([] as TodoItemDto[]);
            })
          );
        })
      )
      .subscribe((results) => {
        this.items = results;
      });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  onSearch(): void {
    const trimmed = this.searchQuery.trim();
    this.searchErrorMessage = '';
    this.search$.next(trimmed);
  }

  private pollSummary(delayMs: number): void {
    timer(delayMs)
      .pipe(
        takeUntil(this.destroy$),
        switchMap(() =>
          this.dashboardService.getSummary().pipe(
            catchError(() => {
              this.pollFailureCount++;
              const backoff = Math.min(
                this.basePollDelayMs * Math.pow(2, this.pollFailureCount),
                this.maxPollDelayMs
              );
              this.summaryErrorMessage = 'Unable to load todo summary. Retrying...';
              this.pollSummary(backoff);
              return EMPTY;
            })
          )
        )
      )
      .subscribe((data) => {
        this.pollFailureCount = 0;
        this.summaryErrorMessage = '';
        this.summary = data;
        this.pollSummary(this.basePollDelayMs);
      });
  }
}
