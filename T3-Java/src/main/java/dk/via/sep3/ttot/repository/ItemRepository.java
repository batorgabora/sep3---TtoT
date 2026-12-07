package dk.via.sep3.ttot.repository;

import dk.via.sep3.ttot.model.Item;
import org.springframework.data.jpa.repository.JpaRepository;

import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

import java.time.Instant;
import java.util.List;

public interface ItemRepository extends JpaRepository<Item, Integer>
{
  List<Item> findAllByOrderByIdAsc();

  @Query("SELECT i FROM Item i WHERE i.goneAt IS NULL OR i.goneAt > :cutoff ORDER BY i.id ASC")
  List<Item> findAllVisible(@Param("cutoff") Instant cutoff);
}
