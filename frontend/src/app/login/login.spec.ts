import { ComponentFixture, TestBed } from '@angular/core/testing';
import {provideRouter} from '@angular/router';
import { of } from 'rxjs';
import { Login } from './login';
import { AuthService } from '../services/auth.service';

describe('Login', () => {
  let component: Login;
  let fixture: ComponentFixture<Login>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue:{
            login: () => of ({}),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Login);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should  have a invalid  form initially', () => {
    expect(component.loginForm.invalid).toBe(true);
  });

  it('should  toggle password visibility' ,() => {
     expect(component.showPassword).toBe(false);
     component.togglePasswordVisibility();
     expect(component.showPassword).toBe(true);
  })
});
