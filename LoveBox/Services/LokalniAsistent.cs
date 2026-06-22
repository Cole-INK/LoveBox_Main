namespace LoveBox.Services
{
    public class LokalniAsistent
    {
        private Random _random = new Random();

        // PREDLOZI ZA KUPONE
        private List<string> _idejeZaKupone = new List<string>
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

        // PREDLOZI ZA USPOMENE / DEJTOVE
        private List<string> _idejeZaUspomene = new List<string>
        {
            "Dan kada smo se prvi put poljubili",
            "Naš najsmešniji trenutak",
            "Ono putovanje koje nikad nećemo zaboraviti",
            "Dan kada sam shvatio/la da te volim",
            "Najbolji koncert na kojem smo bili",
            "Naša prva zajednička večera",
            "Onaj put kad smo pokisli do kože"
        };

        // PREDLOZI ZA DNEVNE PORUKE
        private List<string> _idejeZaPoruke = new List<string>
        {
            "Zato što tvoj osmeh može da mi popravi i najgori dan.",
            "Zato što se uz tebe osećam kao da sam kod kuće, gde god da smo.",
            "Zato što uvek znaš kako da me nasmeješ.",
            "Zato što si moj najveći oslonac.",
            "Zato što obožavam tvoj smisao za humor.",
            "Zato što sa tobom i obična šetnja postaje avantura."
        };

        public string DajIdejuZaKupon()
        {
            int index = _random.Next(_idejeZaKupone.Count);
            return _idejeZaKupone[index];
        }

        public string DajIdejuZaUspomenu()
        {
            int index = _random.Next(_idejeZaUspomene.Count);
            return _idejeZaUspomene[index];
        }

        public string DajIdejuZaPoruku()
        {
            int index = _random.Next(_idejeZaPoruke.Count);
            return _idejeZaPoruke[index];
        }
    }
}
