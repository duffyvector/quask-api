


using System;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class CreateContactForLookupInput
{

		[StringLength(ContactConsts.MaxFirstNameLength, MinimumLength = ContactConsts.MinFirstNameLength)]
		public string FirstName { get; set; }

		
		[StringLength(ContactConsts.MaxLastNameLength, MinimumLength = ContactConsts.MinLastNameLength)]
		public string LastName { get; set; }

		
		[StringLength(ContactConsts.MaxAddress1Length, MinimumLength = ContactConsts.MinAddress1Length)]
		public string Address1 { get; set; }

		
		[StringLength(ContactConsts.MaxAddress2Length, MinimumLength = ContactConsts.MinAddress2Length)]
		public string Address2 { get; set; }

		
		public string Country { get; set; }

		
		[StringLength(ContactConsts.MaxCityLength, MinimumLength = ContactConsts.MinCityLength)]
		public string City { get; set; }

		
		[StringLength(ContactConsts.MaxStateLength, MinimumLength = ContactConsts.MinStateLength)]
		public string State { get; set; }

		
		[StringLength(ContactConsts.MaxPostalCodeLength, MinimumLength = ContactConsts.MinPostalCodeLength)]
		public string PostalCode { get; set; }

		
		public bool IsProvisional { get; set; }

		
		[StringLength(ContactConsts.MaxSourceLength, MinimumLength = ContactConsts.MinSourceLength)]
		public string Source { get; set; }

		
		public DateTime ProvisionDate { get; set; }

		
}
