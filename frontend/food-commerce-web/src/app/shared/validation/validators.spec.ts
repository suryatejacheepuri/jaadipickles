import { FormControl, FormGroup } from '@angular/forms';
import {
  controlError,
  emailAddress,
  fullName,
  indianMobile,
  matchingFields,
  normalizeIndianMobile,
  passwordRequirements,
  strongPassword,
} from './validators';

describe('validators', () => {
  describe('strongPassword', () => {
    it.each(['Mango&Chilli42', 'Gongura#Pickle9', 'Ünïcode-Pässw0rd'])('accepts %s', (value) => {
      expect(strongPassword(new FormControl(value))).toBeNull();
    });

    it.each([
      ['Short1!', 'weakPassword'],
      ['alllowercase12!', 'weakPassword'],
      ['ALLUPPERCASE12!', 'weakPassword'],
      ['NoDigitsHere!!', 'weakPassword'],
      ['NoSymbols1234', 'weakPassword'],
      ['Aaaaa1!xyzQ', 'passwordRepeats'],
    ])('rejects %s', (value, error) => {
      expect(strongPassword(new FormControl(value))).toHaveProperty(error);
    });

    it('flags overly long passwords', () => {
      expect(strongPassword(new FormControl('Aa1!xyzw'.repeat(17)))).toEqual({ passwordTooLong: true });
    });

    it('leaves empty values to the required validator', () => {
      expect(strongPassword(new FormControl(''))).toBeNull();
    });

    it('reports each requirement individually', () => {
      expect(passwordRequirements('abc').map((r) => r.met)).toEqual([false, false, true, false, false]);
    });
  });

  describe('emailAddress', () => {
    it.each(['asha@example.com', 'a.b+tag@mail.example.co.in', '  asha@example.in  '])('accepts %s', (value) => {
      expect(emailAddress(new FormControl(value))).toBeNull();
    });

    it.each(['asha', 'asha@', 'asha@example', 'as ha@example.com', '@example.com', 'asha@-bad.com'])('rejects %s', (value) => {
      expect(emailAddress(new FormControl(value))).toEqual({ email: true });
    });
  });

  describe('Indian mobile numbers', () => {
    it.each([
      ['9876543210', '9876543210'],
      ['+91 98765 43210', '9876543210'],
      ['919876543210', '9876543210'],
      ['09876543210', '9876543210'],
      ['(987) 654-3210', '9876543210'],
    ])('normalises %s', (input, expected) => {
      expect(normalizeIndianMobile(input)).toBe(expected);
    });

    it.each(['5876543210', '98765', '98765432101', 'abcdefghij', ''])('rejects %s', (input) => {
      expect(normalizeIndianMobile(input)).toBeNull();
    });

    it('validator mirrors normalisation', () => {
      expect(indianMobile(new FormControl('98765 43210'))).toBeNull();
      expect(indianMobile(new FormControl('12345'))).toEqual({ mobile: true });
    });
  });

  describe('fullName', () => {
    it.each(["Asha Rao", "D'Souza", 'Sri Lakshmi K.', 'Anne-Marie'])('accepts %s', (value) => {
      expect(fullName(new FormControl(value))).toBeNull();
    });

    it('rejects very short names and digits', () => {
      expect(fullName(new FormControl('A'))).toEqual({ nameTooShort: true });
      expect(fullName(new FormControl('R2D2'))).toEqual({ nameCharacters: true });
    });
  });

  describe('matchingFields', () => {
    it('sets and clears a mismatch error on the confirmation control', () => {
      const group = new FormGroup(
        { password: new FormControl('Mango&Chilli42'), confirm: new FormControl('Mango&Chilli43') },
        { validators: matchingFields('password', 'confirm') },
      );
      expect(group.controls.confirm.hasError('mismatch')).toBe(true);

      group.controls.confirm.setValue('Mango&Chilli42');
      expect(group.controls.confirm.errors).toBeNull();
    });
  });

  describe('controlError', () => {
    it('stays silent until the control is touched or the form is submitted', () => {
      const control = new FormControl('', { validators: () => ({ required: true }) });
      expect(controlError(control, 'Email', false)).toBeNull();
      expect(controlError(control, 'Email', true)).toBe('Email is required.');
    });

    it('prefers server-provided messages', () => {
      const control = new FormControl('x');
      control.setErrors({ server: 'An account with this email already exists.' });
      control.markAsTouched();
      expect(controlError(control, 'Email', false)).toBe('An account with this email already exists.');
    });
  });
});
