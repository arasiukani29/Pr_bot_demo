import { Component, OnDestroy, OnInit } from '@angular/core';
import { interval, Subject } from 'rxjs';
import { switchMap, takeUntil } from 'rxjs/operators';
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
        switchMap(() => this.dashboardService.getSummary())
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
    this.dashboardService.searchTodos(this.searchQuery).subscribe((results) => {
      this.items = results;
    });
  }
}
