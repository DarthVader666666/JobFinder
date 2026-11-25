<script setup>
import { helper } from "@/helper";
import ToggleSwitch from "primevue/toggleswitch";
import { computed } from "vue";
import { useStore } from "vuex";
import FindersComponent from "./FindersComponent.vue";

const props = defineProps({
  disableSources: {
    type: Boolean,
    default: false,
  },
});

const emit = defineEmits(["resetFirstPage"]);

const store = useStore();
const finders = computed(() => store.getters.getFinders);
const allFindersChecked = computed(() => store.getters.getAllFindersChecked);

function checkFinder(finder, checked) {
  store.commit("checkFinder", { source: finder.source, active: checked });
  store.dispatch("updateFilteredJobs");
  emit("resetFirstPage");
  store.commit("setHasMoreJobs", false);
  helper.scrollUp();
}

function toggleAllSources(value) {
  store.commit("setAllFindersChecked", value);
  store.dispatch("updateFilteredJobs");
  emit("resetFirstPage");
  store.commit("setHasMoreJobs", false);
  helper.scrollUp();
}
</script>

<template>
  <div class="sources">
    <div class="sources-toggle">
      <ToggleSwitch
        :modelValue="allFindersChecked"
        @update:modelValue="toggleAllSources($event)"
        :disabled="props.disableSources"
      />
      <span>Все источники</span>
    </div>
  </div>
  <FindersComponent
    :disabled="props.disableSources"
    :finders="finders"
    @checkFinder="checkFinder"
  >
  </FindersComponent>
</template>

<style scoped>
.sources {
  display: flex;
  gap: 5px;
  align-items: center;
  justify-content: center;
}

.sources-toggle {
  display: flex;
  align-items: center;
  gap: 10px;
  padding-bottom: 10px;
}
</style>
