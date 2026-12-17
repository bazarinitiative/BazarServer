using BazarServer.Controllers;
using BazarServer.Entity.Storage;
using BazarServer.Infrastructure.Repository;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BazarServer.Controllers.Tests
{
	[TestClass()]
	public class UserQueryControllerBookmarkTests
	{
		const string UserID = "viewer";
		const string PostID1 = "post0000000000000000000000001";
		const string PostID2 = "post0000000000000000000000002";

		static UserQueryController CreateController(Mock<IPostRepository> postRepository)
		{
			var logger = new Mock<ILogger<UserCommandController>>();
			var userRepository = new Mock<IUserRepository>();
			var commandRepository = new Mock<ICommandRepository>();
			return new UserQueryController(logger.Object, userRepository.Object, postRepository.Object, commandRepository.Object);
		}

		[TestMethod()]
		public async Task GetUserBookmarksSkipsMissingPostTest()
		{
			var post = new Post { postID = PostID1, userID = "author", content = "hello" };
			var bookmarks = new List<Bookmark>
			{
				new Bookmark(PostID1) { userID = UserID, commandTime = 2 },
				new Bookmark(PostID2) { userID = UserID, commandTime = 1 },
			};
			var mock = new Mock<IPostRepository>();
			mock.Setup(x => x.GetUserBookmarks(UserID, 0, 20)).ReturnsAsync(bookmarks);
			mock.Setup(x => x.GetPostsAsync(It.IsAny<List<string>>()))
				.ReturnsAsync(new Dictionary<string, Post> { [PostID1] = post });
			mock.Setup(x => x.GetPostStatisticAsync(It.IsAny<List<string>>()))
				.ReturnsAsync(new Dictionary<string, PostStatistic> { [PostID1] = new PostStatistic(PostID1) });
			mock.Setup(x => x.GetPostLikeAsync(It.IsAny<string>(), It.IsAny<List<string>>()))
				.ReturnsAsync(new Dictionary<string, bool> { [PostID1] = false });
			mock.Setup(x => x.GetPostBookmarkAsync(It.IsAny<string>(), It.IsAny<List<string>>()))
				.ReturnsAsync(new Dictionary<string, bool> { [PostID1] = true });

			var controller = CreateController(mock);
			var resp = await controller.GetUserBookmarks(UserID, 0, 20);

			resp.success.Should().BeTrue();
			resp.data.Should().HaveCount(1);
			resp.data[0].bookmark.postID.Should().Be(PostID1);
			resp.data[0].post.post.postID.Should().Be(PostID1);
		}

		[TestMethod()]
		public async Task GetUserBookmarksReturnsExistingPostsTest()
		{
			var post1 = new Post { postID = PostID1, userID = "author", content = "one" };
			var post2 = new Post { postID = PostID2, userID = "author", content = "two" };
			var bookmarks = new List<Bookmark>
			{
				new Bookmark(PostID1) { userID = UserID, commandTime = 2 },
				new Bookmark(PostID2) { userID = UserID, commandTime = 1 },
			};
			var mock = new Mock<IPostRepository>();
			mock.Setup(x => x.GetUserBookmarks(UserID, 0, 20)).ReturnsAsync(bookmarks);
			mock.Setup(x => x.GetPostsAsync(It.IsAny<List<string>>()))
				.ReturnsAsync(new Dictionary<string, Post> { [PostID1] = post1, [PostID2] = post2 });
			mock.Setup(x => x.GetPostStatisticAsync(It.IsAny<List<string>>()))
				.ReturnsAsync(new Dictionary<string, PostStatistic>
				{
					[PostID1] = new PostStatistic(PostID1),
					[PostID2] = new PostStatistic(PostID2),
				});
			mock.Setup(x => x.GetPostLikeAsync(It.IsAny<string>(), It.IsAny<List<string>>()))
				.ReturnsAsync(new Dictionary<string, bool> { [PostID1] = false, [PostID2] = false });
			mock.Setup(x => x.GetPostBookmarkAsync(It.IsAny<string>(), It.IsAny<List<string>>()))
				.ReturnsAsync(new Dictionary<string, bool> { [PostID1] = true, [PostID2] = true });

			var controller = CreateController(mock);
			var resp = await controller.GetUserBookmarks(UserID, 0, 20);

			resp.success.Should().BeTrue();
			resp.data.Should().HaveCount(2);
			resp.data.Select(x => x.bookmark.postID).Should().Equal(PostID1, PostID2);
		}
	}
}
