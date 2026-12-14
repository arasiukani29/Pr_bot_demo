import { Component, OnDestroy, OnInit } from '@angular/core';
import { EMPTY, interval, Subject } from 'rxjs';
import { catchError, switchMap, takeUntil } from 'rxjs/operators';
import { TodoDashboardService, TodoItemDto, TodoSummary } from '../../services/todo-dashboard.service';

@Component({
  selector: 'app-todo-dashboard',
  templateUrl: './todo-dashboard.component.html'
})
export class TodoDashboardComponent implements OnInit, OnDestroy {
  summary: TodoSummary | null = null;
  items: TodoItemDto[] = [];
  searchQuery = '';
  private destroy$ = new Subject<void>();

  constructor(public dashboardService: TodoDashboardService) {}

  ngOnInit(): void {
    interval(5000)
      .pipe(
        takeUntil(this.destroy$),
        switchMap(() =>
          this.dashboardService.getSummary().pipe(catchError(() => EMPTY))
        )
      )
      .subscribe((data) => {
        this.summary = data;
      });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  onSearch(): void {
    const trimmed = this.searchQuery.trim();
    if (!trimmed) {
      return;
    }

    this.dashboardService
      .searchTodos(trimmed)
      .pipe(
        takeUntil(this.destroy$),
        catchError(() => EMPTY)
      )
      .subscribe((results) => {
        this.items = results;
      });
  }
}
