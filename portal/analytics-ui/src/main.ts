import { bootstrapApplication } from '@angular/platform-browser';
import { provideCharts, withDefaultRegisterables } from 'ng2-charts';
import { AppComponent } from './app/app.component';

bootstrapApplication(AppComponent, {
  providers: [provideCharts(withDefaultRegisterables())]
}).catch(error => console.error('Portal analytics bootstrap failed', error));