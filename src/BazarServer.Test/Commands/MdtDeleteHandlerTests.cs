using BazarServer.Application.Commands;
using BazarServer.Entity.Commands;
using BazarServer.Entity.Storage;
using BazarServer.Infrastructure.Repository;
using BazarServer.Infrastructure.Storage;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace BazarServer.Application.Commands.Tests
{
	[TestClass()]
	public class MdtDeleteHandlerTests
	{
		const string UserID = "userA";
		const string ChannelID = "channelA";

		static (MdtDeleteHandler handler, Mock<IGenericMongoCollection<Following>> connFollowing, Mock<IUserRepository> userRepository)
			CreateHandler(Following following)
		{
			var mediator = new Mock<IMediator>();
			var logger = new Mock<ILogger<MdtDeleteHandler>>();
			var connPost = new Mock<IGenericMongoCollection<Post>>();
			var connLike = new Mock<IGenericMongoCollection<Like>>();
			var connFollowing = new Mock<IGenericMongoCollection<Following>>();
			var connChannel = new Mock<IGenericMongoCollection<Channel>>();
			var postRepository = new Mock<IPostRepository>();
			var userRepository = new Mock<IUserRepository>();
			var connChannelMember = new Mock<IGenericMongoCollection<ChannelMember>>();
			var connBookmark = new Mock<IGenericMongoCollection<Bookmark>>();

			connFollowing
				.Setup(x => x.FirstOrDefaultAsync(It.IsAny<Expression<Func<Following, bool>>>()))
				.ReturnsAsync(following);
			connFollowing
				.Setup(x => x.RemoveAsync(It.IsAny<Expression<Func<Following, bool>>>()))
				.Returns(Task.CompletedTask);

			var handler = new MdtDeleteHandler(
				mediator.Object, logger.Object,
				connPost.Object, connLike.Object, connFollowing.Object, connChannel.Object,
				postRepository.Object, userRepository.Object, connChannelMember.Object, connBookmark.Object);

			return (handler, connFollowing, userRepository);
		}

		static MdtRequest<DeleteCmd> MakeRequest()
		{
			var cmd = new DeleteCmd
			{
				userID = UserID,
				commandID = "cmd1",
				commandTime = 123,
				commandType = "Delete",
				deleteType = "Following",
				targetID = ChannelID,
			};
			return new MdtRequest<DeleteCmd>("cmd1", UserID, 123, cmd, "test");
		}

		[TestMethod()]
		public async Task DeleteChannelFollowingTest()
		{
			var following = new Following { userID = UserID, targetType = "Channel", targetID = ChannelID };
			var (handler, connFollowing, userRepository) = CreateHandler(following);

			var resp = await handler.Handle(MakeRequest(), CancellationToken.None);

			resp.success.Should().BeTrue();
			connFollowing.Verify(x => x.RemoveAsync(It.IsAny<Expression<Func<Following, bool>>>()), Times.Once);
			userRepository.Verify(
				x => x.UpsertUserStatisticAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()),
				Times.Never);
		}

		[TestMethod()]
		public async Task DeleteUserFollowingTest()
		{
			var following = new Following { userID = UserID, targetType = "User", targetID = ChannelID };
			var (handler, connFollowing, userRepository) = CreateHandler(following);

			var resp = await handler.Handle(MakeRequest(), CancellationToken.None);

			resp.success.Should().BeTrue();
			connFollowing.Verify(x => x.RemoveAsync(It.IsAny<Expression<Func<Following, bool>>>()), Times.Once);
			userRepository.Verify(x => x.UpsertUserStatisticAsync(UserID, 0, 0, -1, 0), Times.Once);
			userRepository.Verify(x => x.UpsertUserStatisticAsync(ChannelID, 0, 0, 0, -1), Times.Once);
		}

		[TestMethod()]
		public async Task DeleteMissingFollowingTest()
		{
			var (handler, connFollowing, userRepository) = CreateHandler(null);

			var resp = await handler.Handle(MakeRequest(), CancellationToken.None);

			resp.success.Should().BeFalse();
			connFollowing.Verify(x => x.RemoveAsync(It.IsAny<Expression<Func<Following, bool>>>()), Times.Never);
			userRepository.Verify(
				x => x.UpsertUserStatisticAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()),
				Times.Never);
		}
	}
}
