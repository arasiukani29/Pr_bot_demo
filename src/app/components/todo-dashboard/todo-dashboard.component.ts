import { Component, OnInit } from '@angular/core';
import { interval } from 'rxjs';
import { switchMap } from 'rxjs/operators';
import { TodoDashboardService, TodoItemDto, TodoSummary } from '../../services/todo-dashboard.service';

@Component({
  selector: 'app-todo-dashboard',
  templateUrl: './todo-dashboard.component.html'
})
export class TodoDashboardComponent implements OnInit {
  summary: TodoSummary | null = null;
  items: TodoItemDto[] = [];
  searchQuery = '';

  constructor(private dashboardService: TodoDashboardService) {}

  ngOnInit(): void {
    // Bug 4 (Resource / Memory Leak): interval subscription is never unsubscribed in ngOnDestroy
    interval(5000)
      .pipe(switchMap(() => this.dashboardService.getSummary()))
      .subscribe((data) => {
        this.summary = data;
      });
  }

  onSearch(): void {
    this.dashboardService.searchTodos(this.searchQuery).subscribe((results) => {
      this.items = results;
    });
  }
}
