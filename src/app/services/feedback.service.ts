import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { FeedbackSubmission, FeedbackResponse } from '../models/feedback.model';

@Injectable({
  providedIn: 'root'
})
export class FeedbackApiService {
  private apiUrl = '/api/feedback';

  constructor(private http: HttpClient) {}

  submitFeedback(submission: FeedbackSubmission): Observable<FeedbackResponse> {
    return this.http.post<FeedbackResponse>(this.apiUrl, submission);
  }

  getFeedback(): Observable<FeedbackSubmission[]> {
    return this.http.get<FeedbackSubmission[]>(this.apiUrl);
  }
}
