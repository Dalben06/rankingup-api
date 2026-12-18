using RankingUp.Application.Accounts.Mappings;
using RankingUp.Application.Accounts.ViewModels;
using RankingUp.Application.Common.Responses;
using RankingUp.Domain.Accounts;
using RankingUp.Domain.Common;
using RankingUp.Domain.Common.Repositories;
using RankingUp.Domain.Players;

namespace RankingUp.Application.Accounts.Services
{
    public class AccountAppService : IAccountAppService
    {
        private readonly IAccountIdentity _accountIdentity;
        private readonly IAccessTokenIssuer _accessTokenIssuer;
        private readonly IUserRepository _userRepository;
        private readonly IPlayerRepository _playerRepository;
        private readonly IUnitOfWork _unitOfWork;

        public AccountAppService(IAccountIdentity accountIdentity, IAccessTokenIssuer accessTokenIssuer,
            IUserRepository userRepository, IPlayerRepository playerRepository, IUnitOfWork unitOfWork)
        {
            _accountIdentity = accountIdentity;
            _accessTokenIssuer = accessTokenIssuer;
            _userRepository = userRepository;
            _playerRepository = playerRepository;
            _unitOfWork = unitOfWork;
        }

        /// <remarks>
        /// The player is written first because the account points to it; when Identity refuses the account, nothing is
        /// committed and the player is rolled back with it.
        /// </remarks>
        public async Task<RequestResponse<AccountViewModel>> SignUp(SignUpViewModel model)
        {
            var notifiable = new Notifiable();

            await _unitOfWork.BeginTransactionAsync();
            var player = await _playerRepository.InsertAsync(new Player(0, model.Name, null, null));
            var user = new User(model.Email, player.Id);
            notifiable.AddNotifications(await _accountIdentity.CreateAsync(user, model.Password));
            if (notifiable.Invalid)
                return new RequestResponse<AccountViewModel>(notifiable);

            player.LinkAccount(user.Id);
            await _playerRepository.UpdateAsync(player);
            await _unitOfWork.CommitAsync();

            return await Account(user, notifiable);
        }

        /// <remarks>Committed whatever the result: a wrong password counts toward the lockout.</remarks>
        public async Task<RequestResponse<AccessTokenViewModel>> SignIn(SignInViewModel model)
        {
            var notifiable = new Notifiable();

            await _unitOfWork.BeginTransactionAsync();
            var check = await _accountIdentity.CheckPasswordAsync(model.Email, model.Password);
            await _unitOfWork.CommitAsync();

            if (check.User is not null)
                return new RequestResponse<AccessTokenViewModel>(_accessTokenIssuer.Issue(check.User).ToViewModel(), notifiable);

            if (check.Status == PasswordCheckStatus.LockedOut)
                notifiable.AddNotification(AuthErrors.LockedOut);
            else
                notifiable.AddNotification(AuthErrors.InvalidCredentials);
            return new RequestResponse<AccessTokenViewModel>(notifiable);
        }

        public async Task<RequestResponse<AccountViewModel>> GetAccount(Guid userUUId)
        {
            var user = await _userRepository.GetById(userUUId);
            if (user is null)
                return new RequestResponse<AccountViewModel>(new Notifiable());

            return await Account(user, new Notifiable());
        }

        public async Task<int?> FindUserId(Guid userUUId)
            => (await _userRepository.GetById(userUUId))?.Id;

        private async Task<RequestResponse<AccountViewModel>> Account(User user, Notifiable notifiable)
        {
            var player = await _playerRepository.GetById(user.PlayerId);
            return player is null
                ? new RequestResponse<AccountViewModel>(notifiable)
                : new RequestResponse<AccountViewModel>(user.ToViewModel(player), notifiable);
        }
    }
}
