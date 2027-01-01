namespace ResolveIt.Core;

public sealed record Link(string Title, string Url);
public sealed record Guide(string En, string Fr, IReadOnlyList<Link> Links);

public static class Guidance
{
    public const string CheckedOn = "2026-12-31";

    public static Guide For(Country country, Category category) =>
        country == Country.France ? France(category) : Uk(category);

    static Guide France(Category c)
    {
        var mediator = new Link("Médiation de la consommation", "https://www.economie.gouv.fr/mediation-conso");
        var signal = new Link("SignalConso", "https://signal.conso.gouv.fr");
        const string enBase = " First complain to the company in writing and keep a copy. If that fails, you can ask a consumer mediator, free of charge, within one year of that complaint. The company must tell you which mediator covers it.";
        const string frBase = " Adressez d'abord une réclamation écrite au professionnel et gardez-en une copie. En cas d'échec, vous pouvez saisir gratuitement un médiateur de la consommation, dans l'année qui suit cette réclamation. Le professionnel doit vous indiquer son médiateur.";
        Guide G(string en, string fr, params Link[] extra) =>
            new(en + enBase, fr + frBase, extra.Append(mediator).Append(signal).ToArray());

        return c switch
        {
            Category.Purchase => G("Goods bought from a business carry a two-year legal guarantee of conformity, claimed from the seller.",
                "Les biens achetés à un professionnel bénéficient de la garantie légale de conformité pendant deux ans, à faire valoir auprès du vendeur.",
                new Link("Garantie légale de conformité", "https://www.economie.gouv.fr/particuliers/garantie-legale-conformite")),
            Category.Flight => new("For flights covered by EU rules, a cancelled ticket must be refunded within 7 days. Fixed compensation of €250 to €600 may also apply, with exceptions. Complain to the airline first. Changes to these rules adopted in 2026 apply from 2027, so check the current text.",
                "Pour les vols couverts par le droit européen, un billet annulé doit être remboursé sous 7 jours. Une indemnité forfaitaire de 250 à 600 € peut s'ajouter, sauf exceptions. Réclamez d'abord auprès de la compagnie. La réforme adoptée en 2026 s'applique à partir de 2027 : vérifiez le texte en vigueur.",
                new[] { new Link("Your Europe: air passenger rights", "https://europa.eu/youreurope/citizens/travel/passenger-rights/air/index_en.htm") }),
            Category.Energy => G("Energy disputes have a dedicated national mediator.", "Les litiges d'énergie relèvent d'un médiateur national.",
                new Link("Médiateur national de l'énergie", "https://www.energie-mediateur.fr")),
            Category.Telecom => G("Phone and internet disputes have a sector mediator. It may accept a case after 1 month if you have already used the operator's consumer service.", "Les litiges téléphoniques et internet relèvent d'un médiateur sectoriel. La saisine peut être possible après 1 mois si vous avez déjà contacté le service consommateurs de l'opérateur.",
                new Link("Médiateur des communications électroniques", "https://www.mediation-telecom.org")),
            Category.Insurance => G("Insurance disputes often go to the insurance mediator. Check your contract.", "Les litiges d'assurance relèvent souvent du médiateur de l'assurance. Vérifiez votre contrat.",
                new Link("La Médiation de l'Assurance", "https://www.mediation-assurance.org")),
            _ => G("Gather your contract, proof of payment and messages.", "Rassemblez contrat, preuves de paiement et messages.")
        };
    }

    static Guide Uk(Category c)
    {
        var advice = new Link("Citizens Advice: consumer", "https://www.citizensadvice.org.uk/consumer/");
        var court = new Link("GOV.UK: make a court claim for money", "https://www.gov.uk/make-court-claim-for-money");
        Guide G(string en, string fr, params Link[] extra) => new(en, fr, extra.Append(advice).Append(court).ToArray());

        return c switch
        {
            Category.Purchase => G("Under the Consumer Rights Act 2015 you claim from the retailer. For faulty goods you can usually reject them for a refund within 30 days. After that, the retailer normally gets one chance to repair or replace.",
                "Selon le Consumer Rights Act 2015, la réclamation vise le vendeur. Pour un bien défectueux, le remboursement peut en général être exigé sous 30 jours. Ensuite, le vendeur a normalement droit à une réparation ou un remplacement."),
            Category.Flight => new("For flights covered by UK261, a cancelled ticket must be refunded within 7 days. Compensation of £220 to £520 may also apply, depending on distance, timing and cause.",
                "Pour les vols couverts par le UK261, un billet annulé doit être remboursé sous 7 jours. Une indemnité de 220 à 520 £ peut s'ajouter selon la distance, les horaires et la cause.",
                new[] { new Link("Civil Aviation Authority", "https://www.caa.co.uk/air-passengers/"), advice }),
            Category.Energy => G("If an energy complaint is still unresolved after 8 weeks, you can go to the Energy Ombudsman.",
                "Sans solution après 8 semaines, vous pouvez saisir l'Energy Ombudsman.",
                new Link("Energy Ombudsman", "https://www.energyombudsman.org")),
            Category.Telecom => G("For complaints raised from 8 April 2026, you can use a dispute scheme after 6 weeks, or sooner with a deadlock letter. Ask your provider which scheme it belongs to.",
                "Pour les réclamations déposées depuis le 8 avril 2026, un recours est possible après 6 semaines, ou avant avec une lettre de blocage. Demandez à l'opérateur son organisme.",
                new Link("Ofcom: complaints", "https://www.ofcom.org.uk/complaints")),
            Category.Insurance or Category.Charges => G("Financial firms usually have up to 8 weeks to give a final response, then you may go to the Financial Ombudsman. Some payment complaints have shorter limits. For non-financial charges, ask which dispute scheme the company uses.",
                "Les établissements financiers ont en général 8 semaines pour répondre, puis le Financial Ombudsman peut être saisi. Certains litiges de paiement ont des délais plus courts.",
                new Link("Financial Ombudsman Service", "https://www.financial-ombudsman.org.uk")),
            _ => G("Complain in writing first, then ask whether the business belongs to a dispute resolution scheme.",
                "Réclamez d'abord par écrit, puis demandez si l'entreprise adhère à un service de règlement des litiges.")
        };
    }
}
