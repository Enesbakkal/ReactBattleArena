namespace ReactBattleArena.Api.Contracts;

public sealed class CreateCharacterRequest
{
    public string Name { get; set; } = string.Empty;
    public string Universe { get; set; } = string.Empty;
    public string? Biography { get; set; }
    public int Rarity { get; set; }
    public int BaseAttack { get; set; }
    public int BaseDefense { get; set; }
    public int BaseSpeed { get; set; }
    public int BaseHealth { get; set; }
    public int BaseTechnique { get; set; }
    public int BaseAccuracy { get; set; }
    public int BaseForesight { get; set; }
    public string? ImageUrl { get; set; }
    public string? CountryCode { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
}
//Controller command'ı doğrudan almak yerine, dışarıya bir request DTO açıyoruz.
