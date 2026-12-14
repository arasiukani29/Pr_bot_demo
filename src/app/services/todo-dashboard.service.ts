import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface TodoSummary {
  owner: string;
  total: number;
  completed: number;
  pending: number;
}

export interface TodoItemDto {
  id: string;
  title: string;
  description?: string;
  isCompleted: boolean;
}

@Injectable({
  providedIn: 'root'
})
export class TodoDashboardService {
  private readonly baseUrl = '/api/todosummary';

  constructor(private http: HttpClient) {}

  getSummary(): Observable<TodoSummary> {
    return this.http.get<TodoSummary>(this.baseUrl);
  }

  searchTodos(query: string): Observable<TodoItemDto[]> {
    return this.http.post<TodoItemDto[]>(`${this.baseUrl}/search`, { query });
  }

  // Bug 3 (Logic - Division by zero): returns NaN when total is 0
  getCompletionPercentage(completed: number, total: number): number {
    return Math.round((completed / total) * 100);
  }
}
