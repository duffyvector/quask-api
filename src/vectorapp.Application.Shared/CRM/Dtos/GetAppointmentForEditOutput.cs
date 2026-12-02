using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class GetAppointmentForEditOutput
{
    public CreateOrEditAppointmentDto Appointment { get; set; }

		public string UserSurname { get; set;}

		public string UserSurname1 { get; set;}

		public string UserName2 { get; set;}

		public string ContactLastName { get; set;}

		public string OpportunityName { get; set;}



}
