using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Concesionario.Models
{
    public class ValidacionPasswordAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            var password = value as string;

            if (string.IsNullOrEmpty(password))
                return new ValidationResult("La contraseña es obligatoria");

            if (password.Length < 8)
                return new ValidationResult("La contraseña debe de tener al menos 8 caracteres");

            if (!password.Any(char.IsUpper))
                return new ValidationResult("La contraseña debe de tener al menos una mayuscula");

            if (!password.Any(char.IsLower))
                return new ValidationResult("La contraseña debe de contener al menos una minuscula");

            // if (!password.Any(char.IsDigit))
                //return new ValidationResult("La contraseña debe contener al menos un número.");

            if (!Regex.IsMatch(password, @"[^a-zA-Z0-9]"))
                return new ValidationResult("La contraseña debe contener al menos un caracter especial");

            //Evitar numeros consecutivos
            for (int i = 0; i< password.Length -2; i++)
            {
                if (char.IsDigit(password[i]) && char.IsDigit(password[i + 1]) && char.IsDigit(password[i + 2]))
                {
                    int d1 = password[i] - '0', d2 = password[i + 1] - '0', d3 = password[i + 2] - '0';
                    if (d2 == d1 + 1 && d3 == d2 + 1)
                        return new ValidationResult("La contraseña no puede contener numeros consecutivos (ej: 123)");
                }
            }

            //Evitar letras consecutivas
            for (int i = 0; i < password.Length - 2; i++)
            {
                char c1=char.ToLower(password[i]);
                char c2=char.ToLower(password[i+1]);
                char c3=char.ToLower(password[i+2]);

                if (char.IsLetter(c1) && char.IsLetter(c2) && char.IsLetter(c3))
                {
                    if (c2 == c1 + 1 && c3 == c2 + 1)
                        return new ValidationResult("La contraseña no puede contener letras consecutivas (ej: abc)");
                }
            }

            return ValidationResult.Success;
        }
    }
}