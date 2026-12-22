import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { TodoDashboardComponent } from './todo-dashboard.component';
import { TodoDashboardService, TodoItemDto, TodoSummary } from '../../services/todo-dashboard.service';

describe('TodoDashboardComponent', () => {
  let component: TodoDashboardComponent;
  let fixture: ComponentFixture<TodoDashboardComponent>;
  let dashboardServiceSpy: jasmine.SpyObj<TodoDashboardService>;

  const mockSummary: TodoSummary = {
    owner: 'user1',
    total: 10,
    completed: 4,
    pending: 6
  };

  beforeEach(async () => {
    dashboardServiceSpy = jasmine.createSpyObj('TodoDashboardService', [
      'getSummary',
      'searchTodos',
      'getCompletionPercentage'
    ]);
    dashboardServiceSpy.getSummary.and.returnValue(of(mockSummary));
    dashboardServiceSpy.searchTodos.and.returnValue(of([]));
    dashboardServiceSpy.getCompletionPercentage.and.returnValue(40);

    await TestBed.configureTestingModule({
      imports: [TodoDashboardComponent],
      providers: [{ provide: TodoDashboardService, useValue: dashboardServiceSpy }]
    }).compileComponents();

    fixture = TestBed.createComponent(TodoDashboardComponent);
    component = fixture.componentInstance;
  });

  it('should load summary on init without error messages', fakeAsync(() => {
    fixture.detectChanges();
    tick(0);
    fixture.detectChanges();

    expect(component.summary).toEqual(mockSummary);
    expect(component.summaryErrorMessage).toBe('');
    expect(component.searchErrorMessage).toBe('');
    expect(component.errorMessage).toBe('');

    fixture.destroy();
  }));

  it('should preserve search error message when pollSummary succeeds', fakeAsync(() => {
    fixture.detectChanges();
    tick(0);

    dashboardServiceSpy.searchTodos.and.returnValue(throwError(() => new Error('Search failed')));
    component.searchQuery = 'groceries';
    component.onSearch();
    fixture.detectChanges();

    expect(component.searchErrorMessage).toBe('Failed to search todos. Please try again.');
    expect(component.errorMessage).toBe('Failed to search todos. Please try again.');

    tick(5000);
    fixture.detectChanges();

    expect(dashboardServiceSpy.getSummary).toHaveBeenCalledTimes(2);
    expect(component.summaryErrorMessage).toBe('');
    expect(component.searchErrorMessage).toBe('Failed to search todos. Please try again.');
    expect(component.errorMessage).toBe('Failed to search todos. Please try again.');

    const errorElement = fixture.nativeElement.querySelector('.error-message') as HTMLElement | null;
    expect(errorElement?.textContent?.trim()).toBe('Failed to search todos. Please try again.');

    fixture.destroy();
  }));

  it('should clear search error on new search without clearing summary error', fakeAsync(() => {
    dashboardServiceSpy.getSummary.and.returnValue(throwError(() => new Error('Summary failed')));
    fixture.detectChanges();
    tick(0);

    expect(component.summaryErrorMessage).toBe('Unable to load todo summary. Retrying...');

    dashboardServiceSpy.searchTodos.and.returnValue(throwError(() => new Error('Search failed')));
    component.searchQuery = 'test';
    component.onSearch();

    expect(component.searchErrorMessage).toBe('Failed to search todos. Please try again.');
    expect(component.summaryErrorMessage).toBe('Unable to load todo summary. Retrying...');
    expect(component.errorMessage).toBe('Unable to load todo summary. Retrying... Failed to search todos. Please try again.');

    const mockItems: TodoItemDto[] = [{ id: '1', title: 'Test Todo', isCompleted: false }];
    dashboardServiceSpy.searchTodos.and.returnValue(of(mockItems));
    component.onSearch();

    expect(component.searchErrorMessage).toBe('');
    expect(component.items).toEqual(mockItems);
    expect(component.summaryErrorMessage).toBe('Unable to load todo summary. Retrying...');
    expect(component.errorMessage).toBe('Unable to load todo summary. Retrying...');

    fixture.destroy();
  }));

  it('should clear summary error when pollSummary recovers after failure', fakeAsync(() => {
    dashboardServiceSpy.getSummary.and.returnValues(
      throwError(() => new Error('Summary failed')),
      of(mockSummary)
    );

    fixture.detectChanges();
    tick(0);

    expect(component.summaryErrorMessage).toBe('Unable to load todo summary. Retrying...');

    tick(10000);

    expect(component.summaryErrorMessage).toBe('');
    expect(component.summary).toEqual(mockSummary);

    fixture.destroy();
  }));
});
