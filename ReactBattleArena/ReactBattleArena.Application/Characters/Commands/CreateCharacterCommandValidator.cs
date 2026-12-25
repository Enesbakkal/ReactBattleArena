using FluentValidation;

namespace ReactBattleArena.Application.Characters.Commands;

public sealed class CreateCharacterCommandValidator : AbstractValidator<CreateCharacterCommand>
{
    public CreateCharacterCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Universe).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Biography).MaximumLength(2000);
        RuleFor(x => x.Rarity).InclusiveBetween(1, 5);
        RuleFor(x => x.BaseAttack).InclusiveBetween(0, 9999);
        RuleFor(x => x.BaseDefense).InclusiveBetween(0, 9999);
        RuleFor(x => x.BaseSpeed).InclusiveBetween(0, 9999);
        RuleFor(x => x.BaseHealth).InclusiveBetween(0, 9999);
        RuleFor(x => x.BaseTechnique).InclusiveBetween(0, 9999);
        RuleFor(x => x.BaseAccuracy).InclusiveBetween(0, 9999);
        RuleFor(x => x.BaseForesight).InclusiveBetween(0, 9999);
        RuleFor(x => x.ImageUrl).MaximumLength(500);
        RuleFor(x => x.ImageUrl).MaximumLength(500);
        //RuleFor(x => x.CountryCode).NotEmpty().Length(2);
        //RuleFor(x => x.Latitude).NotNull().InclusiveBetween(-90m, 90m);
        //RuleFor(x => x.Longitude).NotNull().InclusiveBetween(-180m, 180m);
        When(HasAnyMapField, () =>
        {
            RuleFor(x => x.CountryCode).NotEmpty().Length(2);
            RuleFor(x => x.Latitude).NotNull().InclusiveBetween(-90m, 90m);
            RuleFor(x => x.Longitude).NotNull().InclusiveBetween(-180m, 180m);
        });
        // When ancak üç alandan biri doluysa çalışır. Hepsi boşsa kural yok, kayıt geçer. JP yazılıp koordinat boşsa When açılır, Latitude NotNull 400 üretir.
    }

    private static bool HasAnyMapField(CreateCharacterCommand x) =>
        !string.IsNullOrWhiteSpace(x.CountryCode)
        || x.Latitude is not null
        || x.Longitude is not null;
}