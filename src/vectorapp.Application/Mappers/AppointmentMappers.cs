using vectorapp.crm;
using vectorapp.crm.Dtos;
using Riok.Mapperly.Abstractions;

namespace vectorapp.Mappers;

[Mapper]
public partial class CreateOrEditAppointmentDtoToAppointmentMapper : MapperBase<CreateOrEditAppointmentDto, Appointment>
{
    public override partial Appointment Map(CreateOrEditAppointmentDto source);
    public override partial void Map(CreateOrEditAppointmentDto source, Appointment destination);
}

[Mapper]
public partial class AppointmentToCreateOrEditAppointmentDtoMapper : MapperBase<Appointment, CreateOrEditAppointmentDto>
{
    public override partial CreateOrEditAppointmentDto Map(Appointment source);
    public override partial void Map(Appointment source, CreateOrEditAppointmentDto destination);
}

[Mapper]
public partial class AppointmentToAppointmentDtoMapper : MapperBase<Appointment, AppointmentDto>
{
    public override partial AppointmentDto Map(Appointment source);
    public override partial void Map(Appointment source, AppointmentDto destination);
}

