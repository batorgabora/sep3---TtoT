package dk.via.sep3.ttot.service;

import dk.via.sep3.ttot.model.Item;
import dk.via.sep3.ttot.repository.ItemRepository;
import dk.via.sep3.ttot.repository.ItemSearchRepository;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.mockito.Mockito;

import java.time.Duration;
import java.time.Instant;
import java.util.List;
import java.util.Optional;

import static org.junit.jupiter.api.Assertions.*;

class ItemServiceTest
{
  private ItemRepository itemRepository;
  private ItemSearchRepository itemSearchRepository;
  private ItemService itemService;
  private Item chair;

  @BeforeEach
  void setUp()
  {
    itemRepository = Mockito.mock(ItemRepository.class);
    itemSearchRepository = Mockito.mock(ItemSearchRepository.class);
    itemService = new ItemService(itemRepository, itemSearchRepository, Duration.ofDays(3));
    chair = new Item("chair", "old but fine", 1, null, "Horsens", 55.86, 9.85, 7);
    Mockito.when(itemRepository.save(chair)).thenReturn(chair);
  }

  @Test
  void getAllVisibleZero()
  {
    Mockito.when(itemRepository.findAllVisible(Mockito.any())).thenReturn(List.of());

    assertTrue(itemService.getAllVisible().isEmpty());
  }

  @Test
  void setGoneZero()
  {
    Mockito.when(itemRepository.findById(1)).thenReturn(Optional.empty());

    assertTrue(itemService.setGone(1, true).isEmpty());
    Mockito.verify(itemRepository, Mockito.never()).save(Mockito.any());
  }

  @Test
  void setGoneOne()
  {
    Mockito.when(itemRepository.findById(1)).thenReturn(Optional.of(chair));

    itemService.setGone(1, true);

    assertNotNull(chair.getGoneAt());
    Mockito.verify(itemRepository).save(chair);
  }

  @Test
  void setGoneBoundaryAlreadyGone()
  {
    Instant firstTime = Instant.parse("2026-12-01T10:00:00Z");
    chair.setGoneAt(firstTime);
    Mockito.when(itemRepository.findById(1)).thenReturn(Optional.of(chair));

    itemService.setGone(1, true);

    assertEquals(firstTime, chair.getGoneAt());
  }

  @Test
  void getPageBoundary()
  {
    itemService.getPage(null, 0, 0);
    itemService.getPage(null, 2, 101);

    Mockito.verify(itemSearchRepository).findPage(null, 1, 1);
    Mockito.verify(itemSearchRepository).findPage(null, 2, 100);
  }

  @Test
  void updateOne()
  {
    Mockito.when(itemRepository.findById(1)).thenReturn(Optional.of(chair));

    itemService.update(1, "table", "oak", 2, "Aarhus", 56.15, 10.2);

    assertEquals("table", chair.getName());
    assertEquals("Aarhus", chair.getLocation());
    assertEquals(7, chair.getUploaderId());
  }
}
