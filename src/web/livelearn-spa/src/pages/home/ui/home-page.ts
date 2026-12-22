import { NgOptimizedImage } from '@angular/common';
import { Component } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import {
  fluentArrowRight,
  fluentCertificate,
  fluentClipboardTask,
  fluentLive,
  fluentVideoClip,
} from '@ng-icons/fluent-ui';

// The public landing page: what LiveLearn offers learners and authors.
@Component({
  selector: 'app-home-page',
  imports: [MatButton, NgIcon, NgOptimizedImage, RouterLink],
  providers: [
    provideIcons({
      fluentArrowRight,
      fluentCertificate,
      fluentClipboardTask,
      fluentLive,
      fluentVideoClip,
    }),
  ],
  templateUrl: './home-page.html',
  styleUrl: './home-page.scss',
})
export class HomePage {
  protected readonly features = [
    {
      icon: 'fluentVideoClip',
      title: 'Video courses',
      text: 'Watch structured lectures, choose the video quality and pick up where you left off.',
    },
    {
      icon: 'fluentLive',
      title: 'Live sessions',
      text: 'Join authors live, ask questions in the chat and learn together in real time.',
    },
    {
      icon: 'fluentClipboardTask',
      title: 'Quizzes and homework',
      text: 'Check what you have learned with quizzes and get feedback on your homework.',
    },
    {
      icon: 'fluentCertificate',
      title: 'Certificates',
      text: 'Complete every lecture and task in a course to earn its certificate.',
    },
  ];
}
