using BrewerySolution.Dto;
using BrewerySolution.Mapper;
using BrewerySolution.Models;

namespace BrewerySolution.Services
{
    public class BreweryMapper : IMapper<BreweryDto, Brewery>, IBreweryMapper
    {
        public Brewery Map(BreweryDto src)
        {
            double? lat = null, lon = null;
            lat = src.latitude;
            lon = src.longitude;
            return new Brewery
            {
                Id = src.id ?? string.Empty,
                Name = src.name ?? string.Empty,
                City = src.city,
                State = src.state,
                Phone = src.phone,
                Latitude = lat,                
                Longitude = lon
            };
        }
    }
}
