package dk.via.sep3.ttot.grpc;

import dk.via.sep3.ttot.model.User;
import dk.via.sep3.ttot.service.UserService;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.mockito.ArgumentCaptor;
import org.mockito.Mockito;
import org.springframework.test.util.ReflectionTestUtils;
import ttot.grpc.CreateUserRequest;
import ttot.grpc.GetUserByIdRequest;
import ttot.grpc.UserMessage;

import java.util.Optional;

import static org.junit.jupiter.api.Assertions.*;

class GrpcUserServerTest
{
  private UserService userService;
  private GrpcUserServer server;
  private StreamObserver<UserMessage> observer;

  @BeforeEach
  void setUp()
  {
    userService = Mockito.mock(UserService.class);
    server = new GrpcUserServer(userService);
    observer = Mockito.mock(StreamObserver.class);
  }

  @Test
  void getUserByIdZero()
  {
    Mockito.when(userService.getById(7)).thenReturn(Optional.empty());

    server.getUserById(GetUserByIdRequest.newBuilder().setId(7).build(), observer);

    assertEquals(Status.Code.NOT_FOUND, sentError());
  }

  @Test
  void getUserByIdOneDoesNotSendPassword()
  {
    User victor = new User("victor", "1234");
    ReflectionTestUtils.setField(victor, "id", 7);
    Mockito.when(userService.getById(7)).thenReturn(Optional.of(victor));

    server.getUserById(GetUserByIdRequest.newBuilder().setId(7).build(), observer);

    Mockito.verify(observer).onNext(UserMessage.newBuilder().setId(7).setUsername("victor").build());
    Mockito.verify(observer).onCompleted();
  }

  @Test
  void createUserExceptionUsernameTaken()
  {
    Mockito.when(userService.register("victor", "1234")).thenReturn(Optional.empty());

    server.createUser(CreateUserRequest.newBuilder().setUsername("victor").setPassword("1234").build(), observer);

    assertEquals(Status.Code.ALREADY_EXISTS, sentError());
  }

  private Status.Code sentError()
  {
    ArgumentCaptor<Throwable> error = ArgumentCaptor.forClass(Throwable.class);
    Mockito.verify(observer).onError(error.capture());
    return Status.fromThrowable(error.getValue()).getCode();
  }
}
