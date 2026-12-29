using Fiscalapi.Common;
using System;
using System.Collections.Generic;

namespace Fiscalapi.Models
{
    public class Person : BaseDto
    {
        //Mandatory fields
        public string LegalName { get; set; }
        public string Email { get; set; }
        public string Password { get; set; } // Contraseña del dashboard: opcional al crear (sin ella la persona no inicia sesión con contraseña) y obligatoria solo si LoginEnabled es true; en Update, null o vacía conserva la actual. Null no se envía y el API nunca la devuelve

        /// <summary>
        /// Acceso al portal (inicio de sesión en el dashboard); no afecta a la API key. Al crear, null o false: la persona
        /// nace sin acceso. En Update, null (sin asignar) no se envía y no cambia el acceso actual; true lo da (la persona
        /// debe tener contraseña o recibirla en <see cref="Password"/>) y false lo quita. Solo lo cambia el owner del
        /// tenant, y el owner siempre lo tiene. En las respuestas llega el acceso efectivo.
        /// </summary>
        public bool? LoginEnabled { get; set; }

        //Optional fields
        public string PhoneNumber { get; set; }

        public string SatTaxRegimeId { get; set; }
        public CatalogDto SatTaxRegime { get; set; }
        public string SatCfdiUseId { get; set; }
        public CatalogDto SatCfdiUse { get; set; }
        public string UserTypeId { get; set; } // "C" (cliente, por omisión al crear) o "U" (usuario). "T" (tenant) solo llega en respuestas: el API lo rechaza al crear y en Update solo lo acepta si la persona ya es "T"
        public CatalogDto UserType { get; set; }
        public string Tin { get; set; } // RFC (Tax Identification Number)
        public string ZipCode { get; set; }
        public string Base64Photo { get; set; }
        public string TaxPassword { get; set; } // Contraseña de la .key que la persona guarda en su perfil; el API no la usa para sellar. Con valor solo para la propia persona y el owner (los demás reciben null). En Update, null la conserva y "" la borra
        public string Curp { get; set; }

        //Foreign person fields (receptor extranjero)
        public string CountryId { get; set; } // Residencia fiscal, catálogo c_Pais (ej. "USA"). Máximo 36 caracteres
        public CatalogDto Country { get; set; }
        public string ForeignTin { get; set; } // NumRegIdTrib. Máximo 40 caracteres

        //Carta manifiesto (solo lectura en la API, lo escribe Manifests.SignAsync)
        public string ManifestStatusId { get; set; } // Ver ManifestStatusIds
        public CatalogDto ManifestStatus { get; set; }

        public int AvailableBalance { get; set; } // Timbres disponibles (solo lectura en la API)
        public int CommittedBalance { get; set; } // Campo heredado: el API ya no lo calcula y siempre vale 0 (solo lectura en la API)
        public int AvailableValidationBalance { get; set; } // Créditos de validación SAT disponibles (solo lectura en la API)
        public List<CreditBalance> Balances { get; set; } // Saldos por tipo de crédito (solo lectura en la API)
        public string TenantId { get; set; }
        public bool IsOwner { get; set; } // true si la persona es el owner de su tenant (solo lectura en la API)
        public DateTime? ValidTo { get; set; } // Fin de vigencia de la persona; la asigna el API, casi siempre null e informativa (solo lectura en la API)

        //Esquema de cobro y plazo de pago (solo lectura en la API)
        public string BillingSchemeId { get; set; } // "Prepaid" o "PayAsYouGo"; lo asigna el API (solo lectura en la API)
        public CatalogDto BillingScheme { get; set; } // Solo lectura en la API
        public string PaymentTermId { get; set; } // Plazo de pago, p. ej. "30"; puede ser null (solo lectura en la API)
        public CatalogDto PaymentTerm { get; set; } // Puede ser null (solo lectura en la API)
    }

    /// <summary>
    /// Saldo de una persona para un tipo de crédito (<see cref="Person.Balances"/>). Solo aparecen los tipos que la persona
    /// ha tenido; un tipo ausente tiene saldo 0. Un tipo que este SDK no conoce conserva su número en <see cref="CreditType"/>.
    /// </summary>
    public class CreditBalance
    {
        public CreditType CreditType { get; set; }
        public int Available { get; set; }
    }

    /// <summary>
    /// Filtros de <c>Persons.GetListAsync</c> (GET /api/v4/people). Cada filtro asignado se aplica y los que quedan en null
    /// no se envían; sin ninguno, la lista es la de siempre (primera página).
    /// </summary>
    public class PersonListFilters
    {
        /// <summary>
        /// Texto a buscar, de 2 a 100 caracteres y sin distinguir mayúsculas: las personas cuya razón social, RFC o correo
        /// lo contiene.
        /// </summary>
        public string Search { get; set; }

        /// <summary>Tipo de persona (<see cref="Person.UserTypeId"/>): T (tenant), U (usuario) o C (cliente), en mayúsculas.</summary>
        public string UserTypeId { get; set; }

        /// <summary>Página, desde 1. Sin ella, el API devuelve la primera.</summary>
        public int? PageNumber { get; set; }

        /// <summary>Tamaño de página (1 a 50). Sin él, el API usa 50.</summary>
        public int? PageSize { get; set; }

        /// <summary>La query string de los filtros asignados, sin el signo ?; vacía si no hay ninguno.</summary>
        internal string ToQueryString() =>
            new QueryStringBuilder()
                .Add("search", Search)
                .Add("userTypeId", UserTypeId)
                .Add("pageNumber", PageNumber)
                .Add("pageSize", PageSize)
                .ToString();
    }

    public class EmployeeData : BaseDto
    {
        public string Curp { get; set; }
        public string EmployerPersonId { get; set; }
        public string EmployeePersonId { get; set; }
        public string EmployeeNumber { get; set; }
        public string SocialSecurityNumber { get; set; }
        public DateTime LaborRelationStartDate { get; set; }
        public CatalogDto SatContractType { get; set; }
        public CatalogDto SatTaxRegimeType { get; set; }
        public CatalogDto SatWorkdayType { get; set; }
        public CatalogDto SatJobRisk { get; set; }
        public CatalogDto SatPaymentPeriodicity { get; set; }
        public CatalogDto SatBank { get; set; }
        public CatalogDto SatPayrollState { get; set; }
        public CatalogDto SatUnionizedStatus { get; set; }
        public string Department { get; set; }
        public string Position { get; set; }
        public string Seniority { get; set; }
        public string SatUnionizedStatusId { get; set; }
        public string SatContractTypeId { get; set; }
        public string SatWorkdayTypeId { get; set; }
        public string SatTaxRegimeTypeId { get; set; }
        public string SatJobRiskId { get; set; }
        public string SatPaymentPeriodicityId { get; set; }
        public string SatBankId { get; set; }
        public string SatPayrollStateId { get; set; }
        public string BankAccount { get; set; }
        public decimal BaseSalaryForContributions { get; set; }
        public decimal IntegratedDailySalary { get; set; }
        public string SubcontractorRfc { get; set; }
        /// <summary>De 0.001 a 100; solo aplica con <see cref="SubcontractorRfc"/>. Sin asignarlo no se envía.</summary>
        public decimal? TimePercentage { get; set; }
    }

    public class EmployerData : BaseDto
    {
        public string PersonId { get; set; }

        /// <summary>
        /// CURP del empleador persona física (Nomina/Emisor/@Curp). Solo aplica en los datos del empleador del emisor
        /// de una factura de nómina por valores (Issuer.EmployerData); en las facturas por referencias el API toma
        /// la CURP de la persona emisora, y los datos de empleador de una persona (Persons.Employer) no la guardan.
        /// </summary>
        public string Curp { get; set; }

        public string EmployerRegistration { get; set; }
        public string OriginEmployerTin { get; set; }
        public CatalogDto SatFundSource { get; set; } // Rename to SatFundingSource
        public string SatFundSourceId { get; set; }
        /// <summary>Exige <see cref="SatFundSourceId"/>. Sin asignarlo no se envía.</summary>
        public decimal? OwnResourceAmount { get; set; }
    }
}