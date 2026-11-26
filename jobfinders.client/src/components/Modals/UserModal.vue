<script setup>
import Dialog from "primevue/dialog";
import Button from "primevue/button";
import AutoComplete from "primevue/autocomplete";
import Checkbox from "primevue/checkbox";
import { computed, ref, watch } from "vue";
import { useStore } from "vuex";
import { searchbarHelper } from "@/searchbarHelper";
import FindersComponent from "../FindersComponent.vue";
import Slider from "primevue/slider";

const props = defineProps({
  toast: {
    type: Object,
  },
});

const emit = defineEmits(["handleLogOut", "handleUserModalClose"]);
const store = useStore();

const autoSearchSetting = computed(() => store.getters.getAutoSearchSetting);
const allFinders = computed(() => store.getters.getFinders || []);

const finders = computed(() => {
  const selectedSources = autoSearchSetting.value?.sources ?? [];

  if (selectedSources.length > 0) {
    return store.getters.getFinders.map((f) =>
      (autoSearchSetting.value.sources ?? []).includes(f.source)
        ? { source: f.source, img: f.img, active: true }
        : { source: f.source, img: f.img, active: false },
    );
  } else {
    return allFinders.value;
  }
});

const autoSearchForm = ref({
  daysSpan: autoSearchSetting.value?.daysSpan ?? 1,
  speciality: autoSearchSetting.value?.speciality,
  location: autoSearchSetting.value?.location,
  sources: autoSearchSetting.value?.sources?.length
    ? [...autoSearchSetting.value.sources]
    : allFinders.value.map((f) => f.source),
  enabled: autoSearchSetting.value?.enabled ?? false,
});

const filteredSpecialities = ref([]);
const filteredLocations = ref([]);
const showAutoSearch = ref(false);

const specialityInvalid = ref(false);

watch(
  autoSearchSetting,
  (setting) => {
    if (!setting) return;

    autoSearchForm.value = {
      daysSpan: setting.daysSpan ?? 1,
      speciality: setting.speciality,
      location: setting.location,
      sources: setting.sources?.length
        ? [...setting.sources]
        : allFinders.value.map((f) => f.source),
      enabled: setting.enabled ?? false,
    };
  },
  { immediate: true },
);

function checkFinder(finder, checked) {
  const includes = autoSearchForm.value.sources.includes(finder.source);

  if ((checked && includes) || (!checked && !includes)) {
    return;
  }

  if (checked && !includes) {
    autoSearchForm.value.sources.push(finder.source);
    return;
  }

  if (!checked && includes) {
    autoSearchForm.value.sources.splice(
      autoSearchForm.value.sources.indexOf(finder.source),
      1,
    );
    return;
  }
}

async function showAutoSearchHandler() {
  if (!autoSearchSetting.value) {
    await store.dispatch("getAutosearch", { toast: props.toast });
  }
  showAutoSearch.value = true;
}

function onHideModal() {
  showAutoSearch.value = false;
  specialityInvalid.value = false;
  emit("handleUserModalClose");
}

function searchSpeciality(event) {
  const query = event.query.toLowerCase();
  filteredSpecialities.value = query
    ? searchbarHelper.specialities.filter((item) =>
        item.toLowerCase().startsWith(query),
      )
    : [...searchbarHelper.specialities];
}

function searchLocation(event) {
  const query = event.query.toLowerCase();
  filteredLocations.value = query
    ? searchbarHelper.locations.filter((item) =>
        item.toLowerCase().startsWith(query),
      )
    : [...searchbarHelper.locations];
}

async function submitAutosearch() {
  if (!autoSearchForm.value.speciality) {
    specialityInvalid.value = true;
    return;
  }
  if (autoSearchForm.value.sources.length === 0) {
    return;
  }

  specialityInvalid.value = false;

  await store.dispatch("setAutosearch", {
    toast: props.toast,
    request: autoSearchForm.value,
  });

  onHideModal();
}

function days(value) {
  if (value === 1 || (value % 10 === 1 && value != 11)) {
    return "день";
  }

  if (
    [2, 3, 4].includes(value) ||
    (value > 21 && [2, 3, 4].includes(value % 10))
  ) {
    return "дня";
  }

  return "дней";
}
</script>
<template>
  <Dialog modal @hide="onHideModal" class="user-modal">
    <template #header
      ><span v-if="showAutoSearch">Автопоиск</span
      ><span v-else>Меню</span></template
    >
    <div v-if="showAutoSearch">
      <div class="autosearch-form">
        <div>
          <Checkbox
            v-model="autoSearchForm.enabled"
            :binary="true"
            inputId="enabled"
          ></Checkbox>
          <label style="padding: 5px" for="enabled">Включить автопоиск</label>
        </div>
        <AutoComplete
          :disabled="!autoSearchForm.enabled"
          v-model="autoSearchForm.speciality"
          :suggestions="filteredSpecialities"
          @complete="searchSpeciality"
          placeholder="Специальность / должность / компания"
          :invalid="specialityInvalid"
          scrollHeight="14rem"
        >
        </AutoComplete>
        <AutoComplete
          :disabled="!autoSearchForm.enabled"
          v-model="autoSearchForm.location"
          :suggestions="filteredLocations"
          @complete="searchLocation"
          placeholder="Город / локация"
          scrollHeight="14rem"
        >
        </AutoComplete>
        <div
          :style="
            autoSearchForm.sources.length
              ? { border: '1px solid transparent', borderRadius: '6px' }
              : { border: '1px solid #f87171', borderRadius: '6px' }
          "
        >
          <FindersComponent
            :disabled="!autoSearchForm.enabled"
            :finders="finders"
            :postfix="'-autosearch'"
            @checkFinder="checkFinder"
          ></FindersComponent>
        </div>

        <div class="days-range">
          <span style="text-align: center"
            >каждые {{ autoSearchForm.daysSpan }}
            {{ days(autoSearchForm.daysSpan) }}</span
          >
          <Slider
            v-model="autoSearchForm.daysSpan"
            :min="1"
            :max="30"
            :disabled="!autoSearchForm.enabled"
          ></Slider>
        </div>
      </div>
      <div style="text-align: center">
        <Button style="margin-top: 20px" @click="submitAutosearch"
          >Сохранить</Button
        >
      </div>
    </div>
    <div v-else class="user-options">
      <Button @click="showAutoSearchHandler" severity="secondary"
        >Автопоиск</Button
      >
      <Button @click="emit('handleLogOut')">Выйти</Button>
    </div>
  </Dialog>
</template>
<style scoped>
.user-options {
  min-width: 200px;
  display: flex;
  flex-direction: column;
  gap: 5px;
}

.autosearch-form {
  min-width: 300px;
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.days-range {
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.user-modal {
  width: 60%;
}

@media (max-widh: 600px) {
  .user-modal {
    width: 100%;
  }
}
</style>
