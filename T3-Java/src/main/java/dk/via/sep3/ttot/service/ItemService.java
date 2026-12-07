///Spring service layer, which sits between the gRPC class and the repository.
package dk.via.sep3.ttot.service;

import dk.via.sep3.ttot.model.Item;
import dk.via.sep3.ttot.repository.ItemRepository;
import dk.via.sep3.ttot.repository.ItemSearchRepository;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.stereotype.Service;

import java.time.Duration;
import java.time.Instant;
import java.time.LocalDate;
import java.util.List;
import java.util.Optional;

@Service
public class ItemService
{
  private static final int MAX_PAGE_SIZE = 100;

  private final ItemRepository itemRepository;
  private final ItemSearchRepository itemSearchRepository;

  private final Duration goneHideAfter;

  public ItemService(ItemRepository itemRepository, ItemSearchRepository itemSearchRepository,
      @Value("${ttot.items.gone-hide-after:3d}") Duration goneHideAfter)
  {
    this.itemRepository = itemRepository;
    this.itemSearchRepository = itemSearchRepository;
    this.goneHideAfter = goneHideAfter;
  }

  public Instant goneCutoff()
  {
    return Instant.now().minus(goneHideAfter);
  }

  public List<Item> getAllVisible()
  {
    return itemRepository.findAllVisible(goneCutoff());
  }

  public Optional<Item> setGone(int id, boolean gone)
  {
    Optional<Item> found = itemRepository.findById(id);
    if (found.isEmpty())
    {
      return Optional.empty();
    }

    Item item = found.get();
    if (gone && item.getGoneAt() == null)
    {
      item.setGoneAt(Instant.now());
    }
    else if (!gone)
    {
      item.setGoneAt(null);
    }
    return Optional.of(itemRepository.save(item));
  }

  public ItemSearchRepository.PageResult getPage(ItemSearchRepository.Filter filter, int page, int pageSize)
  {
    int safePage = Math.max(1, page);
    int safeSize = Math.min(MAX_PAGE_SIZE, Math.max(1, pageSize));
    return itemSearchRepository.findPage(filter, safePage, safeSize);
  }

  public List<ItemSearchRepository.UploaderSummary> searchUploaders(String query, int limit)
  {
    return itemSearchRepository.searchUploaders(query, Math.min(50, Math.max(1, limit)), goneCutoff());
  }

  public List<Item> getAll()
  {
    return itemRepository.findAllByOrderByIdAsc();
  }

  public Optional<Item> getById(int id)
  {
    return itemRepository.findById(id);
  }

  public Item save(Item item)
  {
    if (item.getUploadDate() == null)
    {
      item.setUploadDate(LocalDate.now());
    }
    return itemRepository.save(item);
  }

  public Optional<Item> update(int id, String name, String description, Integer categoryId,
      String location, Double latitude, Double longitude)
  {
    Optional<Item> found = itemRepository.findById(id);
    if (found.isEmpty())
    {
      return Optional.empty();
    }

    Item item = found.get();
    item.setName(name);
    item.setDescription(description);
    item.setCategoryId(categoryId);
    item.setLocation(location);
    item.setLatitude(latitude);
    item.setLongitude(longitude);

    return Optional.of(itemRepository.save(item));
  }

  public void delete(int id)
  {
    itemRepository.deleteById(id);
  }
}