package dk.via.sep3.ttot.grpc;

import dk.via.sep3.ttot.model.Item;
import dk.via.sep3.ttot.repository.UserRepository;
import dk.via.sep3.ttot.service.ItemService;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.mockito.ArgumentCaptor;
import org.mockito.Mockito;
import org.springframework.test.util.ReflectionTestUtils;
import ttot.grpc.DeleteItemRequest;
import ttot.grpc.GetItemByIdRequest;
import ttot.grpc.GetItemsPageRequest;
import ttot.grpc.ItemMessage;

import java.util.Optional;

import static org.junit.jupiter.api.Assertions.*;

class GrpcItemServerTest
{
  private ItemService itemService;
  private GrpcItemServer server;
  private StreamObserver observer;

  @BeforeEach
  void setUp()
  {
    itemService = Mockito.mock(ItemService.class);
    server = new GrpcItemServer(itemService, Mockito.mock(UserRepository.class));
    observer = Mockito.mock(StreamObserver.class);
  }

  @Test
  void getItemByIdZero()
  {
    Mockito.when(itemService.getById(1)).thenReturn(Optional.empty());

    server.getItemById(GetItemByIdRequest.newBuilder().setId(1).build(), observer);

    assertEquals(Status.Code.NOT_FOUND, sentError());
  }

  @Test
  void getItemByIdOne()
  {
    Item chair = new Item("chair", null, 1, null, "Horsens", 55.86, 9.85, 7);
    ReflectionTestUtils.setField(chair, "id", 1);
    Mockito.when(itemService.getById(1)).thenReturn(Optional.of(chair));

    server.getItemById(GetItemByIdRequest.newBuilder().setId(1).build(), observer);

    ArgumentCaptor<ItemMessage> sent = ArgumentCaptor.forClass(ItemMessage.class);
    Mockito.verify(observer).onNext(sent.capture());
    Mockito.verify(observer).onCompleted();
    assertEquals("chair", sent.getValue().getName());
    assertEquals("", sent.getValue().getDescription());
  }

  @Test
  void getItemByIdException()
  {
    Mockito.when(itemService.getById(1)).thenThrow(new IllegalStateException("no database"));

    server.getItemById(GetItemByIdRequest.newBuilder().setId(1).build(), observer);

    assertEquals(Status.Code.INTERNAL, sentError());
  }

  @Test
  void getItemsPageExceptionBadDate()
  {
    server.getItemsPage(GetItemsPageRequest.newBuilder().setDateFrom("2026-02-30").build(), observer);

    assertEquals(Status.Code.INVALID_ARGUMENT, sentError());
  }

  @Test
  void deleteItemZero()
  {
    Mockito.when(itemService.getById(1)).thenReturn(Optional.empty());

    server.deleteItem(DeleteItemRequest.newBuilder().setId(1).build(), observer);

    assertEquals(Status.Code.NOT_FOUND, sentError());
    Mockito.verify(itemService, Mockito.never()).delete(1);
  }

  private Status.Code sentError()
  {
    ArgumentCaptor<Throwable> error = ArgumentCaptor.forClass(Throwable.class);
    Mockito.verify(observer).onError(error.capture());
    return Status.fromThrowable(error.getValue()).getCode();
  }
}
