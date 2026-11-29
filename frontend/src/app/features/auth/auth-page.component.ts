import { Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { PasswordModule } from 'primeng/password';
import { firstValueFrom } from 'rxjs';
import { toErrorMessage } from '../../core/api-error';
import { AuthService } from '../../core/auth/auth.service';
import { ColorModeToggleComponent } from '../../shared/color-mode-toggle.component';
import { LanguageSwitcherComponent } from '../../shared/language-switcher.component';
import { SoundSettingsMenuComponent } from '../../shared/sound-settings-menu.component';

type AuthMode  = 'login' | 'register';
type AuthField = 'fullName' | 'email' | 'password';

const DEMO_ACCOUNT_EMAIL    = 'demo@taskmanager.dev';
const DEMO_ACCOUNT_PASSWORD = 'Demo123!';
const FULL_NAME_MAX_LENGTH  = 100;
const PASSWORD_MIN_LENGTH   = 8;
const AT_LEAST_ONE_LETTER_AND_ONE_DIGIT = /^(?=.*[A-Za-z])(?=.*\d).+$/;

@Component({
  selector: 'app-auth-page',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    TranslatePipe,
    LanguageSwitcherComponent,
    ColorModeToggleComponent,
    SoundSettingsMenuComponent,
    ButtonModule,
    CardModule,
    InputTextModule,
    PasswordModule,
    MessageModule,
  ],
  templateUrl: './auth-page.component.html',
  styleUrl:    './auth-page.component.scss',
})
export class AuthPageComponent {
  private readonly auth        = inject(AuthService);
  private readonly router      = inject(Router);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  readonly demoAccountEmail    = DEMO_ACCOUNT_EMAIL;
  readonly demoAccountPassword = DEMO_ACCOUNT_PASSWORD;

  readonly mode = signal<AuthMode>(
    inject(ActivatedRoute).snapshot.data['mode'] === 'register' ? 'register' : 'login',
  );
  readonly isRegisterMode = computed(() => this.mode() === 'register');
  readonly submitting     = signal(false);
  readonly submitError    = signal<string | null>(null);

  readonly form = this.formBuilder.group({
    fullName: [''],
    email:    ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(PASSWORD_MIN_LENGTH)]],
  });

  constructor() {
    if (this.isRegisterMode()) {
      this.requireFullNameAndStrongerPassword();
    } else {
      this.prefillDemoAccount();
    }
  }

  shouldShowError(field: AuthField): boolean {
    const control = this.form.controls[field];
    return control.invalid && (control.touched || control.dirty);
  }

  async submit(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.submitError.set(null);
    const { fullName, email, password } = this.form.getRawValue();
    try {
      await firstValueFrom(
        this.isRegisterMode()
          ? this.auth.register({ fullName, email, password })
          : this.auth.login({ email, password }),
      );
      await this.router.navigate(['/tasks']);
    } catch (error) {
      this.submitError.set(toErrorMessage(error));
    } finally {
      this.submitting.set(false);
    }
  }

  private requireFullNameAndStrongerPassword(): void {
    const fullName = this.form.controls.fullName;
    fullName.setValidators([Validators.required, Validators.maxLength(FULL_NAME_MAX_LENGTH)]);
    fullName.updateValueAndValidity();
    this.form.controls.password.addValidators(Validators.pattern(AT_LEAST_ONE_LETTER_AND_ONE_DIGIT));
  }

  private prefillDemoAccount(): void {
    this.form.patchValue({ email: DEMO_ACCOUNT_EMAIL, password: DEMO_ACCOUNT_PASSWORD });
  }
}
