using System.Globalization;
using System.Text;

namespace LoveBox.Services
{
    /// <summary>
    /// Local mock recommendation/AI engine. Holds creative seed content and
    /// implements <see cref="IPorukaGenerator"/> so it can be swapped for a real
    /// LLM-backed generator (e.g. Gemini) without touching any page.
    /// </summary>
    public class LokalniAsistent : IPorukaGenerator
    {
        private readonly Random _random = new();

        // Remember the last index served per list so the same idea is never
        // returned twice in a row (users notice immediate repeats).
        private int _lastKupon = -1;
        private int _lastUspomena = -1;
        private int _lastPoruka = -1;

        private readonly List<string> _idejeZaKupone = new()
        {
            "Masaža leđa od 30 minuta 💆‍♀️",
            "Veče bez telefona i društvenih mreža 📵",
            "Ja plaćam večeru po tvom izboru 🍕",
            "Filmski maraton (ti biraš filmove) 🎬",
            "Oslobađanje od pranja sudova na 3 dana 🍽️",
            "Spremam ti omiljeni doručak u krevet ☕",
            "Jedna pobeda u svađi (bez pogovora) 🏆",
            "Piknik u prirodi ovog vikenda 🌳",
            "Noćno krstarenje autom kroz grad uz našu muziku 🚗"
        };

        private readonly List<string> _idejeZaUspomene = new()
        {
            "Dan kada smo se prvi put poljubili",
            "Naš najsmešniji trenutak",
            "Ono putovanje koje nikad nećemo zaboraviti",
            "Dan kada sam shvatio/la da te volim",
            "Najbolji koncert na kojem smo bili",
            "Naša prva zajednička večera",
            "Onaj put kad smo pokisli do kože"
        };

        private readonly List<string> _idejeZaPoruke = new()
        {
            "Zato što tvoj osmeh može da mi popravi i najgori dan.",
            "Zato što se uz tebe osećam kao da sam kod kuće, gde god da smo.",
            "Zato što uvek znaš kako da me nasmeješ.",
            "Zato što si moj najveći oslonac.",
            "Zato što obožavam tvoj smisao za humor.",
            "Zato što sa tobom i obična šetnja postaje avantura."
        };

        public string DajIdejuZaKupon() => DajNasumicno(_idejeZaKupone, ref _lastKupon);
        public string DajIdejuZaUspomenu() => DajNasumicno(_idejeZaUspomene, ref _lastUspomena);
        public string DajIdejuZaPoruku() => DajNasumicno(_idejeZaPoruke, ref _lastPoruka);

        private string DajNasumicno(List<string> lista, ref int last)
        {
            if (lista.Count == 0) return string.Empty;
            if (lista.Count == 1) return lista[0];

            int index;
            do
            {
                index = _random.Next(lista.Count);
            } while (index == last);

            last = index;
            return lista[index];
        }

        /// <summary>
        /// Mock implementation of the message generator. Matching is
        /// diacritic- and case-insensitive so "oci", "OČI" and "oči" all match.
        /// When the real Gemini wrapper is ready, swap the DI registration to a
        /// different IPorukaGenerator implementation; pages stay unchanged.
        /// </summary>
        public Task<List<string>> GenerisiPredlogeAsync(string opisPartnera)
        {
            var predlozi = new List<string>
            {
                "Zato što i pored svih mojih mana, ti biraš da budeš tu.",
                "Zato što me tvoj osmeh leči i kad mi je najteže.",
                "Zato što je svaki dan sa tobom nova, prelepa avantura."
            };

            var opis = Normalizuj(opisPartnera);

            if (Sadrzi(opis, "oci")) predlozi.Add("Zato što se u tvojim očima gubim iznova svaki dan.");
            if (Sadrzi(opis, "tvrdoglav")) predlozi.Add("Zato što volim čak i tu tvoju preslatku tvrdoglavost.");
            if (Sadrzi(opis, "witcher") || Sadrzi(opis, "igric") || Sadrzi(opis, "gejm") || Sadrzi(opis, "game"))
                predlozi.Add("Zato što si ti moj omiljeni Player 2 u životu.");
            if (Sadrzi(opis, "ljut")) predlozi.Add("Zato što si najslađa na svetu kad se ljutiš na mene.");
            if (Sadrzi(opis, "mac") || Sadrzi(opis, "mack") || Sadrzi(opis, "mjau"))
                predlozi.Add("Zato što si umiljata baš kao tvoje mace koje toliko voliš.");

            predlozi.Add("Zato što me razumeš i kada ne izgovorim ni reč.");
            predlozi.Add("Zato što uz tebe želim da budem bolji čovek.");

            return Task.FromResult(predlozi);
        }

        private static bool Sadrzi(string normalizedHaystack, string asciiNeedle) =>
            normalizedHaystack.Contains(asciiNeedle, StringComparison.Ordinal);

        /// <summary>Lowercases and strips diacritics so Serbian input matches regardless of accents.</summary>
        private static string Normalizuj(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;

            // Handle Serbian-specific letters that don't decompose via NFD.
            var pre = input.ToLowerInvariant()
                .Replace('č', 'c').Replace('ć', 'c')
                .Replace('š', 's').Replace('ž', 'z')
                .Replace("đ", "dj");

            var normalized = pre.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(normalized.Length);
            foreach (var c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
