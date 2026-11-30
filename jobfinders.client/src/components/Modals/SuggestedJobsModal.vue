<script setup>
import Dialog from "primevue/dialog";
import JobList from "../JobList.vue";
import { useStore } from "vuex";
import { computed } from "vue";
import { helper } from "@/helper.js";

const props = defineProps({
  toast: {
    type: Object,
    default: null,
  },
});

const store = useStore();
const suggestedJobs = computed(() => store.getters.getSuggestedJobs);
</script>

<template>
  <Dialog
    modal
    :draggable="false"
    :style="{
      width: '100vw',
      maxWidth: '600px',
      backgroundColor: 'var(--BACGROUND-COLOR-MODAL)',
    }"
  >
    <template #header
      ><span style="color: white">Рекомендованные вакансии</span></template
    >
    <div v-for="(suggestedJob, index) in suggestedJobs" :key="index">
      <div style="text-align: center; padding: 20px 0 10px 0">
        <span style="color: white">{{
          helper.toShortDate(suggestedJob.timeSuggested)
        }}</span>
      </div>

      <JobList
        v-if="suggestedJob.jobs.length"
        :jobs="suggestedJob.jobs"
        :usePagination="false"
        :toast="props.toast"
      ></JobList>
      <div v-else style="text-align: center; padding: 0 0 10px 0">
        <span style="color: lightgray">Новых вакансий не найдено</span>
      </div>
    </div>
  </Dialog>
</template>
<style scoped></style>
