using AutoMapper;
using RankingUp.Application.Clubs.Mappings;
using RankingUp.Application.Clubs.ViewModels;
using RankingUp.Application.Sports.Mappings;
using RankingUp.Application.Sports.ViewModels;
using RankingUp.Domain.Clubs;
using RankingUp.Domain.Common.Extensions;
using RankingUp.Domain.Sports;
using RankingUp.Player.Application.ViewModel;
using RankingUp.Player.Domain.Entities;

namespace RankingUp.Player.Application.AutoMapper
{
    public class RankingUpPlayerProfile : Profile
    {

        public RankingUpPlayerProfile()
        {
            CreateMap<Sport, SportViewModel>().ConvertUsing(sport => sport.ToViewModel());
            CreateMap<Club, ClubViewModel>().ConvertUsing(club => club.ToViewModel());
            CreateMap<PlayerCreateViewModel, Players>()
                .ConstructUsing(p => new Players(p.UserId, p.Name, p.Description, p.Phone))
                .ForMember(dest => dest.Phone, src => src.MapFrom(src => src.Phone.OnlyNumbers()))
                .ForMember(dest => dest.UUId, src => src.MapFrom(src => src.UUId == Guid.Empty ? Guid.NewGuid() : src.UUId))
                .ReverseMap();
            CreateMap<Players, PlayerViewModel>().ReverseMap();
            CreateMap<PlayerSports, PlayerSportViewModel>().ReverseMap();
            CreateMap<PlayerClubs, PlayerClubViewModel>().ReverseMap();
        }
    }
}
